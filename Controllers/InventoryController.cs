using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using MySql.Data.MySqlClient;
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

        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE type = @type", connection);
        typeCheck.Parameters.AddWithValue("@type", dto.Type.ToLower());
        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());
        if (exists == 0) return BadRequest("Unknown type");

        var statusCmd = new MySqlCommand(
            "SELECT id FROM status WHERE LOWER(status) = LOWER(@status)", connection);
        statusCmd.Parameters.AddWithValue("@status", dto.Status);
        var statusId = await statusCmd.ExecuteScalarAsync();
        if (statusId == null) return BadRequest("Invalid status");

        // ── resolve building ────────────────────────────────────────────────
        int? buildingId = dto.BuildingId;
        if (buildingId == null && !string.IsNullOrWhiteSpace(dto.NewBuilding))
        {
            var buildingCmd = new MySqlCommand(
                "INSERT INTO building (name) VALUES (@name); SELECT LAST_INSERT_ID();", connection);
            buildingCmd.Parameters.AddWithValue("@name", dto.NewBuilding.Trim());
            buildingId = Convert.ToInt32(await buildingCmd.ExecuteScalarAsync());
        }

        // ── resolve room ────────────────────────────────────────────────────
        int? roomId = dto.RoomId;
        if (roomId == null && !string.IsNullOrWhiteSpace(dto.NewRoom))
        {
            var roomCmd = new MySqlCommand(
                "INSERT INTO room (name) VALUES (@name); SELECT LAST_INSERT_ID();", connection);
            roomCmd.Parameters.AddWithValue("@name", dto.NewRoom.Trim());
            roomId = Convert.ToInt32(await roomCmd.ExecuteScalarAsync());
        }

        // ── resolve loc ─────────────────────────────────────────────────────
        int? locId = null;
        if (buildingId.HasValue && roomId.HasValue)
        {
            var locCheck = new MySqlCommand(
                "SELECT id FROM loc WHERE buildingid = @b AND roomid = @r LIMIT 1", connection);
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
                    "INSERT INTO loc (buildingid, roomid) VALUES (@b, @r); SELECT LAST_INSERT_ID();", connection);
                locCmd.Parameters.AddWithValue("@b", buildingId.Value);
                locCmd.Parameters.AddWithValue("@r", roomId.Value);
                locId = Convert.ToInt32(await locCmd.ExecuteScalarAsync());
            }
        }

        // ── insert item ─────────────────────────────────────────────────────
        var insertCmd = new MySqlCommand($@"
            INSERT INTO `{dto.Type.ToLower()}` (tag, serialno, status_id, `from`, locid)
            VALUES (@tag, @serial, @statusId, @fromId, @locId)", connection);
        insertCmd.Parameters.AddWithValue("@tag", dto.Tag);
        insertCmd.Parameters.AddWithValue("@serial", string.IsNullOrEmpty(dto.Serial) ? DBNull.Value : dto.Serial);
        insertCmd.Parameters.AddWithValue("@statusId", statusId);
        insertCmd.Parameters.AddWithValue("@fromId", dto.FromId.HasValue ? dto.FromId.Value : DBNull.Value);
        insertCmd.Parameters.AddWithValue("@locId", locId.HasValue ? locId.Value : DBNull.Value);

        await insertCmd.ExecuteNonQueryAsync();
        return Ok(new { message = "Item added successfully." });
    }


    [HttpGet("debug")]
    public async Task<IActionResult> Debug()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var typeNames = new List<string>();
        using var typesQuery = new MySqlCommand(
            "SELECT type FROM type_peri WHERE type IS NOT NULL", connection);
        using var typeReader = await typesQuery.ExecuteReaderAsync();
        while (await typeReader.ReadAsync())
            typeNames.Add(typeReader.GetString(0));

        return Ok(new { types = typeNames, connOk = true });
    }

    [HttpGet("debug2")]
    public async Task<IActionResult> Debug2()
    {
        try
        {
            using var connection = new MySqlConnection(_connStr);
            await connection.OpenAsync();

            var typeNames = new List<string> { "avrs", "lan", "hdmi", "monitor", "powercord", "keyboard", "mouse" };

            var directCheckSql = @"
                SELECT COLUMN_NAME 
                FROM INFORMATION_SCHEMA.COLUMNS 
                WHERE TABLE_SCHEMA = DATABASE() 
                  AND TABLE_NAME = 'units'
                  AND COLUMN_NAME IN (" +
                string.Join(",", typeNames.Select(t => $"'{t}_id'")) + ")";

            var directTypes = new List<string>();
            using var colCmd = new MySqlCommand(directCheckSql, connection);
            using var colReader = await colCmd.ExecuteReaderAsync();
            while (await colReader.ReadAsync())
                directTypes.Add(colReader.GetString(0).Replace("_id", ""));

            var periCheckSql = @"
                SELECT COLUMN_NAME 
                FROM INFORMATION_SCHEMA.COLUMNS 
                WHERE TABLE_SCHEMA = DATABASE() 
                  AND TABLE_NAME = 'peripernalia'
                  AND COLUMN_NAME IN (" +
                string.Join(",", typeNames.Where(t => !directTypes.Contains(t)).Select(t => $"'{t}_id'")) + ")";

            var periTypes = new List<string>();
            using var periCmd = new MySqlCommand(periCheckSql, connection);
            using var periReader = await periCmd.ExecuteReaderAsync();
            while (await periReader.ReadAsync())
                periTypes.Add(periReader.GetString(0).Replace("_id", ""));

            return Ok(new { 
                directTypes, 
                periTypes,
                directSql = directCheckSql,
                periSql = periCheckSql
                });
            }

        catch (Exception ex)
        {
            return Ok(new { error = ex.Message, inner = ex.InnerException?.Message });
        }
    }

    [HttpGet("debug3")]
    public async Task<IActionResult> Debug3()
    {
        try
        {
            using var connection = new MySqlConnection(_connStr);
            await connection.OpenAsync();

            var typeNames = new List<(string type, string displayName)>();
            using (var typesQuery = new MySqlCommand(
                "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE type IS NOT NULL", connection))
            {
                using var typeReader = await typesQuery.ExecuteReaderAsync();
                while (await typeReader.ReadAsync())
                    typeNames.Add((typeReader.GetString(0), typeReader.GetString(1)));
            }

            var directTypes = new HashSet<string>();
            var inList = string.Join(",", typeNames.Select(t => $"'{t.type}_id'"));
            using (var colCmd = new MySqlCommand($@"
                SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS 
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'units'
                AND COLUMN_NAME IN ({inList})", connection))
            {
                using var colReader = await colCmd.ExecuteReaderAsync();
                while (await colReader.ReadAsync())
                    directTypes.Add(colReader.GetString(0).Replace("_id", ""));
            }

            var periTypes = new HashSet<string>();
            var periCandidates = typeNames.Where(t => !directTypes.Contains(t.type)).ToList();
            if (periCandidates.Any())
            {
                var periInList = string.Join(",", periCandidates.Select(t => $"'{t.type}_id'"));
                using var periCmd = new MySqlCommand($@"
                    SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS 
                    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'peripernalia'
                    AND COLUMN_NAME IN ({periInList})", connection);
                using var periReader = await periCmd.ExecuteReaderAsync();
                while (await periReader.ReadAsync())
                    periTypes.Add(periReader.GetString(0).Replace("_id", ""));
            }

            // build the sql but DON'T execute — just return it
            var unionParts = typeNames.Select(t =>
            {
                string unitIdSubquery, buildingExpr, roomExpr, fromExpr;
                if (directTypes.Contains(t.type))
                {
                    unitIdSubquery = $"(SELECT u.id FROM units u WHERE u.{t.type}_id = p.id LIMIT 1)";
                    buildingExpr   = $"COALESCE((SELECT u.building FROM units u WHERE u.{t.type}_id = p.id LIMIT 1), p.building)";
                    roomExpr       = $"COALESCE((SELECT u.room FROM units u WHERE u.{t.type}_id = p.id LIMIT 1), p.room)";
                    fromExpr       = $"COALESCE((SELECT u.`from` FROM units u WHERE u.{t.type}_id = p.id LIMIT 1), p.`from`)";
                }
                else if (periTypes.Contains(t.type))
                {
                    unitIdSubquery = $"(SELECT u.id FROM units u JOIN peripernalia pr ON u.peri_id = pr.id WHERE pr.{t.type}_id = p.id LIMIT 1)";
                    buildingExpr   = $"COALESCE((SELECT u.building FROM units u JOIN peripernalia pr ON u.peri_id = pr.id WHERE pr.{t.type}_id = p.id LIMIT 1), p.building)";
                    roomExpr       = $"COALESCE((SELECT u.room FROM units u JOIN peripernalia pr ON u.peri_id = pr.id WHERE pr.{t.type}_id = p.id LIMIT 1), p.room)";
                    fromExpr       = $"COALESCE((SELECT u.`from` FROM units u JOIN peripernalia pr ON u.peri_id = pr.id WHERE pr.{t.type}_id = p.id LIMIT 1), p.`from`)";
                }
                else
                {
                    unitIdSubquery = "NULL";
                    buildingExpr   = "p.building";
                    roomExpr       = "p.room";
                    fromExpr       = "p.`from`";
                }

                return $@"SELECT p.id AS id, '{t.displayName}' AS category, '{t.type}' AS type_key,
                    p.tag, p.serialno AS serial, s.status AS status,
                    {unitIdSubquery} AS unit_no, {buildingExpr} AS building,
                    {roomExpr} AS room, {fromExpr} AS `from`
                    FROM `{t.type}` p LEFT JOIN status s ON p.status_id = s.id";
            });

            var sql = string.Join(" UNION ALL ", unionParts) + " ORDER BY category";

            // try executing and catch the exact error
            try
            {
                var items = new List<object>();
                using var cmd = new MySqlCommand(sql, connection);
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    items.Add(new { id = reader["id"].ToString(), category = reader["category"].ToString() });

                return Ok(new { directTypes, periTypes, rowCount = items.Count, sql });
            }
            catch (Exception sqlEx)
            {
                return Ok(new { directTypes, periTypes, sqlError = sqlEx.Message, sql });
            }
        }
        catch (Exception ex)
        {
            return Ok(new { error = ex.Message, inner = ex.InnerException?.Message });
        }
    }
}

public class AddItemDto
{
    public string Type       { get; set; } = "";
    public string Tag        { get; set; } = "";
    public string? Serial    { get; set; }
    public string Status     { get; set; } = "";
    public int?   FromId     { get; set; }
    public int?   BuildingId { get; set; }
    public string? NewBuilding { get; set; }
    public int?   RoomId     { get; set; }
    public string? NewRoom   { get; set; }
    public string? NewFrom { get; set; }
}