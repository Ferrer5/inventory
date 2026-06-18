using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using MySqlConnector;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly string? _connStr;

    public InventoryController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }
    private async Task LogActivity(
        MySqlConnection connection,
        string action,
        string description)
    {
        using var cmd = new MySqlCommand(@"
            INSERT INTO activity_log (description, action, time)
            VALUES (@description, @action, NOW())
        ", connection);

        cmd.Parameters.AddWithValue("@description", description);
        cmd.Parameters.AddWithValue("@action", action.ToUpper());

        await cmd.ExecuteNonQueryAsync();
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetList()
    {
        static string EscapeSqlString(string value) => value.Replace("'", "''");
        static string EscapeIdentifier(string value) => value.Replace("`", "``");
        static IEnumerable<string> FkCandidates(string type)
        {
            yield return $"{type}_id";

            if (type.EndsWith("s", StringComparison.OrdinalIgnoreCase) && type.Length > 1)
                yield return $"{type[..^1]}_id";
        }

        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        // 1. Load all types
        var typeNames = new List<(string type, string displayName)>();
        using (var typesQuery = new MySqlCommand(
            "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE type IS NOT NULL", connection))
        {
            using var typeReader = await typesQuery.ExecuteReaderAsync();
            while (await typeReader.ReadAsync())
                typeNames.Add((typeReader.GetString(0), typeReader.GetString(1)));
        }

        if (typeNames.Count == 0) return Ok(new List<object>());

        // 2. Detect direct FK types on units (e.g. monitor_id, keyboard_id, mouse_id)
        var directTypeColumns = new Dictionary<string, string>();
        var candidateColumns = typeNames
            .SelectMany(t => FkCandidates(t.type))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var inList = string.Join(",", candidateColumns.Select(c => $"'{EscapeSqlString(c)}'"));
        using (var colCmd = new MySqlCommand($@"
            SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'units'
            AND COLUMN_NAME IN ({inList})", connection))
        {
            using var colReader = await colCmd.ExecuteReaderAsync();
            while (await colReader.ReadAsync())
            {
                var columnName = colReader.GetString(0);
                var matchingType = typeNames.FirstOrDefault(t =>
                    FkCandidates(t.type).Contains(columnName, StringComparer.OrdinalIgnoreCase));

                if (!string.IsNullOrEmpty(matchingType.type))
                    directTypeColumns[matchingType.type] = columnName;
            }
        }

        // 3. Detect peri FK types on peripernalia (e.g. avr_id, lan_id, hdmi_id, powercord_id)
        var periTypeColumns = new Dictionary<string, string>();
        var periCandidates = typeNames.Where(t => !directTypeColumns.ContainsKey(t.type)).ToList();
        if (periCandidates.Any())
        {
            var periCandidateColumns = periCandidates
                .SelectMany(t => FkCandidates(t.type))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var periInList = string.Join(",", periCandidateColumns.Select(c => $"'{EscapeSqlString(c)}'"));
            using var periCmd = new MySqlCommand($@"
                SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'peripernalia'
                AND COLUMN_NAME IN ({periInList})", connection);
            using var periReader = await periCmd.ExecuteReaderAsync();
            while (await periReader.ReadAsync())
            {
                var columnName = periReader.GetString(0);
                var matchingType = periCandidates.FirstOrDefault(t =>
                    FkCandidates(t.type).Contains(columnName, StringComparer.OrdinalIgnoreCase));

                if (!string.IsNullOrEmpty(matchingType.type))
                    periTypeColumns[matchingType.type] = columnName;
            }
        }

        // 4. Build UNION ALL
        // building/room: COALESCE(unit's locid location, item's own locid location)
        // from: always from the item itself (p.from), never overridden
        var unionParts = typeNames.Select(t =>
        {
            string unitIdSubquery, buildingIdExpr, roomIdExpr, buildingExpr, roomExpr;
            var typeTable = EscapeIdentifier(t.type);

            if (directTypeColumns.TryGetValue(t.type, out var directColumn))
            {
                var fkColumn = EscapeIdentifier(directColumn);
                unitIdSubquery = $@"(SELECT u.id FROM units u WHERE u.`{fkColumn}` = p.id LIMIT 1)";
                buildingIdExpr = $@"COALESCE(
                                    (SELECT l.buildingid FROM units u JOIN loc l ON u.locid = l.id WHERE u.`{fkColumn}` = p.id LIMIT 1),
                                    (SELECT l.buildingid FROM loc l WHERE l.id = p.locid))";
                roomIdExpr     = $@"COALESCE(
                                    (SELECT l.roomid FROM units u JOIN loc l ON u.locid = l.id WHERE u.`{fkColumn}` = p.id LIMIT 1),
                                    (SELECT l.roomid FROM loc l WHERE l.id = p.locid))";
                buildingExpr   = $@"COALESCE(
                                    (SELECT b.name FROM units u JOIN loc l ON u.locid = l.id JOIN building b ON l.buildingid = b.id WHERE u.`{fkColumn}` = p.id LIMIT 1),
                                    (SELECT b.name FROM loc l JOIN building b ON l.buildingid = b.id WHERE l.id = p.locid))";
                roomExpr       = $@"COALESCE(
                                    (SELECT r.name FROM units u JOIN loc l ON u.locid = l.id JOIN room r ON l.roomid = r.id WHERE u.`{fkColumn}` = p.id LIMIT 1),
                                    (SELECT r.name FROM loc l JOIN room r ON l.roomid = r.id WHERE l.id = p.locid))";
            }
            else if (periTypeColumns.TryGetValue(t.type, out var periColumn))
            {
                var fkColumn = EscapeIdentifier(periColumn);
                unitIdSubquery = $@"(SELECT u.id FROM units u JOIN peripernalia pr ON u.peri_id = pr.id WHERE pr.`{fkColumn}` = p.id LIMIT 1)";
                buildingIdExpr = $@"COALESCE(
                                    (SELECT l.buildingid FROM units u JOIN peripernalia pr ON u.peri_id = pr.id JOIN loc l ON u.locid = l.id WHERE pr.`{fkColumn}` = p.id LIMIT 1),
                                    (SELECT l.buildingid FROM loc l WHERE l.id = p.locid))";
                roomIdExpr     = $@"COALESCE(
                                    (SELECT l.roomid FROM units u JOIN peripernalia pr ON u.peri_id = pr.id JOIN loc l ON u.locid = l.id WHERE pr.`{fkColumn}` = p.id LIMIT 1),
                                    (SELECT l.roomid FROM loc l WHERE l.id = p.locid))";
                buildingExpr   = $@"COALESCE(
                                    (SELECT b.name FROM units u JOIN peripernalia pr ON u.peri_id = pr.id JOIN loc l ON u.locid = l.id JOIN building b ON l.buildingid = b.id WHERE pr.`{fkColumn}` = p.id LIMIT 1),
                                    (SELECT b.name FROM loc l JOIN building b ON l.buildingid = b.id WHERE l.id = p.locid))";
                roomExpr       = $@"COALESCE(
                                    (SELECT r.name FROM units u JOIN peripernalia pr ON u.peri_id = pr.id JOIN loc l ON u.locid = l.id JOIN room r ON l.roomid = r.id WHERE pr.`{fkColumn}` = p.id LIMIT 1),
                                    (SELECT r.name FROM loc l JOIN room r ON l.roomid = r.id WHERE l.id = p.locid))";
            }
            else
            {
                unitIdSubquery = "NULL";
                buildingIdExpr = "(SELECT l.buildingid FROM loc l WHERE l.id = p.locid)";
                roomIdExpr     = "(SELECT l.roomid FROM loc l WHERE l.id = p.locid)";
                buildingExpr   = "(SELECT b.name FROM loc l JOIN building b ON l.buildingid = b.id WHERE l.id = p.locid)";
                roomExpr       = "(SELECT r.name FROM loc l JOIN room r ON l.roomid = r.id WHERE l.id = p.locid)";
            }

            return $@"
                SELECT
                    p.id              AS id,
                    '{EscapeSqlString(t.displayName)}' AS category,
                    '{EscapeSqlString(t.type)}'        AS type_key,
                    p.tag,
                    p.serialno        AS serial,
                    s.status          AS status,
                    {unitIdSubquery}  AS unit_no,
                    {buildingIdExpr}  AS building_id,
                    {buildingExpr}    AS building,
                    {roomIdExpr}      AS room_id,
                    {roomExpr}        AS room,
                    p.`from`          AS from_id,
                    f.source          AS `from`
                FROM `{typeTable}` p
                LEFT JOIN status s ON p.status_id = s.id
                LEFT JOIN `from` f ON p.`from` = f.id";
        });

        var sql = string.Join(" UNION ALL ", unionParts) + " ORDER BY category";

        var items = new List<object>();
        using var cmd = new MySqlCommand(sql, connection);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new
            {
                id       = Convert.ToInt32(reader["id"]),
                category = reader["category"].ToString(),
                type_key = reader["type_key"].ToString(),
                tag      = reader["tag"]?.ToString(),
                serial   = reader["serial"]?.ToString(),
                unit_no  = reader.IsDBNull(reader.GetOrdinal("unit_no"))
                               ? (int?)null
                               : Convert.ToInt32(reader["unit_no"]),
                building_id = reader.IsDBNull(reader.GetOrdinal("building_id"))
                               ? (int?)null
                               : Convert.ToInt32(reader["building_id"]),
                building = reader["building"]?.ToString(),
                room_id  = reader.IsDBNull(reader.GetOrdinal("room_id"))
                               ? (int?)null
                               : Convert.ToInt32(reader["room_id"]),
                room     = reader["room"]?.ToString(),
                from_id  = reader.IsDBNull(reader.GetOrdinal("from_id"))
                               ? (int?)null
                               : Convert.ToInt32(reader["from_id"]),
                from     = reader["from"]?.ToString(),
                status   = reader["status"]?.ToString()
            });
        }

        return Ok(items);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var query = new MySqlCommand(
            "SELECT id, type, COALESCE(display_name, type) AS display_name FROM type_peri", connection);

        var categories = new List<object>();
        using var reader = await query.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            categories.Add(new
            {
                id           = reader["id"],
                name         = reader["type"].ToString(),
                display_name = reader["display_name"].ToString()
            });
        }

        return Ok(categories);
    }
    [HttpPost("additem")]
    public async Task<IActionResult> AddItem([FromBody] AddItemDto dto)
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();
    
        var inputType = dto.Type.Trim();
    
        // ── Resolve actual type name (handles display_name aliases like Unit → sysunit) ──
        var resolveCmd = new MySqlCommand(@"
            SELECT type FROM type_peri 
            WHERE LOWER(type) = LOWER(@input) 
               OR LOWER(display_name) = LOWER(@input)
            LIMIT 1", connection);
        resolveCmd.Parameters.AddWithValue("@input", inputType);
        var resolvedType = (await resolveCmd.ExecuteScalarAsync())?.ToString();
    
        // If found, use the real table name; otherwise treat input as new type
        var newType = (resolvedType ?? inputType).ToLower().Trim();
    
        // sanitize — only allow alphanumeric and underscores
        if (!System.Text.RegularExpressions.Regex.IsMatch(newType, @"^[a-z0-9_]+$"))
            return BadRequest("Invalid type name. Only letters, numbers, and underscores allowed.");
    
        // ── Only create new table if type truly doesn't exist ────────────────
        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE LOWER(type) = @type", connection);
        typeCheck.Parameters.AddWithValue("@type", newType);
        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());

        if (exists == 0)
        {
            var createTable = new MySqlCommand($@"
                CREATE TABLE IF NOT EXISTS `{newType}` (
                    id        INT(11)      NOT NULL AUTO_INCREMENT,
                    tag       VARCHAR(255) NULL DEFAULT NULL,
                    status_id INT(11)      NULL DEFAULT NULL,
                    serialno  VARCHAR(255) NULL DEFAULT NULL,
                    locid     INT(11)      NULL DEFAULT NULL,
                    `from`    INT(11)      NULL DEFAULT NULL,
                    PRIMARY KEY (id),
                    CONSTRAINT `fk_{newType}_status`
                        FOREIGN KEY (status_id) REFERENCES status(id),
                    CONSTRAINT `fk_{newType}_loc`
                        FOREIGN KEY (locid) REFERENCES loc(id),
                    CONSTRAINT `fk_{newType}_from`
                        FOREIGN KEY (`from`) REFERENCES `from`(id)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;", connection);

            await createTable.ExecuteNonQueryAsync();

            var insertType = new MySqlCommand(
                "INSERT INTO type_peri (type, display_name) VALUES (@type, @display)",
                connection);

            insertType.Parameters.AddWithValue("@type", newType);
            insertType.Parameters.AddWithValue("@display", dto.Type.Trim());

            await insertType.ExecuteNonQueryAsync();

            // LOG NEW TYPE
            await LogActivity(
                connection,
                "INSERT",
                $"New type created: {newType.ToUpper()}"
            );
        }

        // ── resolve status ──────────────────────────────────────────────────
        var statusCmd = new MySqlCommand(
            "SELECT id FROM status WHERE LOWER(status) = LOWER(@status)",
            connection);

        statusCmd.Parameters.AddWithValue("@status", dto.Status);

        var statusId = await statusCmd.ExecuteScalarAsync();

        if (statusId == null)
            return BadRequest("Invalid status");

        // ── resolve building ────────────────────────────────────────────────
        int? buildingId = dto.BuildingId;

        if (buildingId == null && !string.IsNullOrWhiteSpace(dto.NewBuilding))
        {
            var buildingCmd = new MySqlCommand(
                "INSERT INTO building (name) VALUES (@name); SELECT LAST_INSERT_ID();",
                connection);

            buildingCmd.Parameters.AddWithValue("@name", dto.NewBuilding.Trim());

            buildingId = Convert.ToInt32(await buildingCmd.ExecuteScalarAsync());

            await LogActivity(
                connection,
                "INSERT",
                $"Building added: {dto.NewBuilding}"
            );
        }

        // ── resolve room ────────────────────────────────────────────────────
        int? roomId = dto.RoomId;

        if (roomId == null && !string.IsNullOrWhiteSpace(dto.NewRoom))
        {
            var roomCmd = new MySqlCommand(
                "INSERT INTO room (name) VALUES (@name); SELECT LAST_INSERT_ID();",
                connection);

            roomCmd.Parameters.AddWithValue("@name", dto.NewRoom.Trim());

            roomId = Convert.ToInt32(await roomCmd.ExecuteScalarAsync());

            await LogActivity(
                connection,
                "INSERT",
                $"Room added: {dto.NewRoom}"
            );
        }

        // ── resolve loc ─────────────────────────────────────────────────────
        int? locId = null;

        if (buildingId.HasValue && roomId.HasValue)
        {
            var locCheck = new MySqlCommand(
                "SELECT id FROM loc WHERE buildingid = @b AND roomid = @r LIMIT 1",
                connection);

            locCheck.Parameters.AddWithValue("@b", buildingId.Value);
            locCheck.Parameters.AddWithValue("@r", roomId.Value);

            var existingLoc = await locCheck.ExecuteScalarAsync();

            if (existingLoc != null)
            {
                locId = Convert.ToInt32(existingLoc);
            }
            else
            {
                var locCmd = new MySqlCommand(
                    "INSERT INTO loc (buildingid, roomid) VALUES (@b, @r); SELECT LAST_INSERT_ID();",
                    connection);

                locCmd.Parameters.AddWithValue("@b", buildingId.Value);
                locCmd.Parameters.AddWithValue("@r", roomId.Value);

                locId = Convert.ToInt32(await locCmd.ExecuteScalarAsync());
            }
        }

        // ── resolve from ────────────────────────────────────────────────────
        int? fromId = dto.FromId;

        if (fromId == null && !string.IsNullOrWhiteSpace(dto.NewFrom))
        {
            var newFromCmd = new MySqlCommand(
                "INSERT INTO `from` (source) VALUES (@source); SELECT LAST_INSERT_ID();",
                connection);

            newFromCmd.Parameters.AddWithValue("@source", dto.NewFrom.Trim());

            fromId = Convert.ToInt32(await newFromCmd.ExecuteScalarAsync());

            await LogActivity(
                connection,
                "INSERT",
                $"New source added: {dto.NewFrom}"
            );
        }

        // ── insert item ─────────────────────────────────────────────────────
        var insertCmd = new MySqlCommand($@"
            INSERT INTO `{newType}` (tag, serialno, status_id, `from`, locid)
            VALUES (@tag, @serial, @statusId, @fromId, @locId)",
            connection);

        insertCmd.Parameters.AddWithValue("@tag", dto.Tag);
        insertCmd.Parameters.AddWithValue("@serial",
            string.IsNullOrEmpty(dto.Serial)
                ? DBNull.Value
                : dto.Serial);

        insertCmd.Parameters.AddWithValue("@statusId", statusId);

        insertCmd.Parameters.AddWithValue("@fromId",
            fromId.HasValue
                ? fromId.Value
                : DBNull.Value);

        insertCmd.Parameters.AddWithValue("@locId",
            locId.HasValue
                ? locId.Value
                : DBNull.Value);

        await insertCmd.ExecuteNonQueryAsync();

        // ─────────────────────────────
        // LOG ITEM INSERT
        // ─────────────────────────────
        await LogActivity(
            connection,
            "INSERT",
            $"{newType.ToUpper()} item added (Tag: {dto.Tag})"
        );

        return Ok(new
        {
            message = "Item added successfully."
        });
    }
}

public class AddItemDto
{
    public string Type { get; set; } = "";
    public string Tag { get; set; } = "";
    public string? Serial { get; set; }
    public string Status { get; set; } = "";
    public int? FromId { get; set; }
    public int? BuildingId { get; set; }
    public string? NewBuilding { get; set; }
    public int? RoomId { get; set; }
    public string? NewRoom { get; set; }
    public string? NewType { get; set; }
    public string? NewFrom { get; set; }
}