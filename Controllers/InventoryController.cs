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

    private static string EscapeSqlString(string value)  => value.Replace("'", "''");
    private static string EscapeIdentifier(string value) => value.Replace("`", "``");
    private static string MappingTable(string type)      => $"u{type}";

    // ─────────────────────────────
    // GET LIST
    // ─────────────────────────────
    [HttpGet("list")]
    public async Task<IActionResult> GetList()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        // 1. Load all types from type_peri
        var typeNames = new List<(string type, string displayName)>();
        using (var typesQuery = new MySqlCommand(
            "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE type IS NOT NULL ORDER BY id",
            connection))
        {
            using var typeReader = await typesQuery.ExecuteReaderAsync();
            while (await typeReader.ReadAsync())
                typeNames.Add((typeReader.GetString(0), typeReader.GetString(1)));
        }

        if (typeNames.Count == 0) return Ok(new List<object>());

        // 2. Check which mapping tables actually exist in the DB right now.
        //    Categories that were toggled OFF have their u{type} tables dropped,
        //    so we must not reference them in the UNION ALL subqueries.
        var existingMappingTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var tablesCmd = new MySqlCommand(@"
            SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME LIKE 'u%'", connection))
        using (var tablesReader = await tablesCmd.ExecuteReaderAsync())
            while (await tablesReader.ReadAsync())
                existingMappingTables.Add(tablesReader.GetString(0));

        // Also check which slot columns still exist on units
        var existingSlotColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var colsCmd = new MySqlCommand(@"
            SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'units'", connection))
        using (var colsReader = await colsCmd.ExecuteReaderAsync())
            while (await colsReader.ReadAsync())
                existingSlotColumns.Add(colsReader.GetString(0));

        // 3. Build UNION ALL — one SELECT per type
        var unionParts = typeNames.Select(t =>
        {
            var typeTable       = EscapeIdentifier(t.type);
            var mappingTableKey = MappingTable(t.type);
            var slotColName     = $"{t.type}_id";

            // Only use the mapping table subquery if both the u{type} table
            // and the units.{type}_id slot column actually exist
            bool hasMappingTable = existingMappingTables.Contains(mappingTableKey);
            bool hasSlotColumn   = existingSlotColumns.Contains(slotColName);
            bool canJoinMapping  = hasMappingTable && hasSlotColumn;

            string unitTagSubquery;
            string buildingExpr;
            string roomExpr;
            string buildingIdExpr;
            string roomIdExpr;

            if (canJoinMapping)
            {
                var mappingTable = EscapeIdentifier(mappingTableKey);
                var slotCol      = EscapeIdentifier(slotColName);

                unitTagSubquery = $@"(
                    SELECT u.tag FROM `{mappingTable}` m
                    JOIN units u ON u.`{slotCol}` = m.record_id
                    WHERE m.item_id = p.id
                    LIMIT 1
                )";

                buildingExpr = $@"COALESCE(
                    (SELECT b.name
                     FROM `{mappingTable}` m
                     JOIN units u    ON u.`{slotCol}` = m.record_id
                     JOIN loc l      ON u.locid = l.id
                     JOIN building b ON l.buildingid = b.id
                     WHERE m.item_id = p.id LIMIT 1),
                    (SELECT b.name FROM loc l JOIN building b ON l.buildingid = b.id WHERE l.id = p.locid)
                )";

                roomExpr = $@"COALESCE(
                    (SELECT r.name
                     FROM `{mappingTable}` m
                     JOIN units u ON u.`{slotCol}` = m.record_id
                     JOIN loc l  ON u.locid = l.id
                     JOIN room r ON l.roomid = r.id
                     WHERE m.item_id = p.id LIMIT 1),
                    (SELECT r.name FROM loc l JOIN room r ON l.roomid = r.id WHERE l.id = p.locid)
                )";

                buildingIdExpr = $@"COALESCE(
                    (SELECT l.buildingid
                     FROM `{mappingTable}` m
                     JOIN units u ON u.`{slotCol}` = m.record_id
                     JOIN loc l  ON u.locid = l.id
                     WHERE m.item_id = p.id LIMIT 1),
                    (SELECT l.buildingid FROM loc l WHERE l.id = p.locid)
                )";

                roomIdExpr = $@"COALESCE(
                    (SELECT l.roomid
                     FROM `{mappingTable}` m
                     JOIN units u ON u.`{slotCol}` = m.record_id
                     JOIN loc l  ON u.locid = l.id
                     WHERE m.item_id = p.id LIMIT 1),
                    (SELECT l.roomid FROM loc l WHERE l.id = p.locid)
                )";
            }
            else
            {
                // Mapping table or slot column doesn't exist (category toggled off)
                // Fall back to item's own locid only — no unit tag available
                unitTagSubquery = "NULL";
                buildingExpr   = "(SELECT b.name FROM loc l JOIN building b ON l.buildingid = b.id WHERE l.id = p.locid)";
                roomExpr       = "(SELECT r.name FROM loc l JOIN room r ON l.roomid = r.id WHERE l.id = p.locid)";
                buildingIdExpr = "(SELECT l.buildingid FROM loc l WHERE l.id = p.locid)";
                roomIdExpr     = "(SELECT l.roomid FROM loc l WHERE l.id = p.locid)";
            }

            return $@"
                SELECT
                    p.id                                    AS id,
                    '{EscapeSqlString(t.displayName)}'      AS category,
                    '{EscapeSqlString(t.type)}'             AS type_key,
                    p.tag,
                    p.serialno                              AS serial,
                    s.status                                AS status,
                    {unitTagSubquery}                       AS unit_no,
                    {buildingIdExpr}                        AS building_id,
                    {buildingExpr}                          AS building,
                    {roomIdExpr}                            AS room_id,
                    {roomExpr}                              AS room,
                    p.`from`                                AS from_id,
                    f.source                                AS `from`
                FROM `{typeTable}` p
                LEFT JOIN status s ON p.status_id = s.id
                LEFT JOIN `from` f ON p.`from`    = f.id";
        });

        var sql = string.Join("\nUNION ALL\n", unionParts) + "\nORDER BY category, tag";

        var items = new List<object>();
        using var cmd    = new MySqlCommand(sql, connection);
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
                               ? (string?)null
                               : reader["unit_no"].ToString(),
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

    // ─────────────────────────────
    // GET CATEGORIES
    // ─────────────────────────────
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var query = new MySqlCommand(
            "SELECT id, type, COALESCE(display_name, type) AS display_name FROM type_peri ORDER BY id",
            connection);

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

    // ─────────────────────────────
    // ADD ITEM
    // ─────────────────────────────
    [HttpPost("additem")]
    public async Task<IActionResult> AddItem([FromBody] AddItemDto dto)
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var inputType = dto.Type.Trim();

        var resolveCmd = new MySqlCommand(@"
            SELECT type FROM type_peri
            WHERE LOWER(type) = LOWER(@input)
               OR LOWER(display_name) = LOWER(@input)
            LIMIT 1", connection);
        resolveCmd.Parameters.AddWithValue("@input", inputType);
        var resolvedType = (await resolveCmd.ExecuteScalarAsync())?.ToString();

        var newType = (resolvedType ?? inputType).ToLower().Trim();

        if (!System.Text.RegularExpressions.Regex.IsMatch(newType, @"^[a-z0-9_]+$"))
            return BadRequest("Invalid type name. Only letters, numbers, and underscores allowed.");

        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE LOWER(type) = @type", connection);
        typeCheck.Parameters.AddWithValue("@type", newType);
        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());

        if (exists == 0)
        {
            // 1. Create item table
            await new MySqlCommand($@"
                CREATE TABLE IF NOT EXISTS `{EscapeIdentifier(newType)}` (
                    id        INT(11)      NOT NULL AUTO_INCREMENT,
                    tag       VARCHAR(255) NULL DEFAULT NULL,
                    status_id INT(11)      NULL DEFAULT NULL,
                    serialno  VARCHAR(255) NULL DEFAULT NULL,
                    locid     INT(11)      NULL DEFAULT NULL,
                    `from`    INT(11)      NULL DEFAULT NULL,
                    PRIMARY KEY (id),
                    CONSTRAINT `fk_{newType}_status` FOREIGN KEY (status_id) REFERENCES status(id),
                    CONSTRAINT `fk_{newType}_loc`    FOREIGN KEY (locid)     REFERENCES loc(id),
                    CONSTRAINT `fk_{newType}_from`   FOREIGN KEY (`from`)    REFERENCES `from`(id)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;", connection)
                .ExecuteNonQueryAsync();

            // 2. Create mapping table u{type}
            await new MySqlCommand($@"
                CREATE TABLE IF NOT EXISTS `{EscapeIdentifier(MappingTable(newType))}` (
                    id        INT NOT NULL AUTO_INCREMENT,
                    record_id INT NULL,
                    item_id   INT NULL,
                    PRIMARY KEY (id),
                    CONSTRAINT `fk_u{newType}_item`
                        FOREIGN KEY (item_id) REFERENCES `{EscapeIdentifier(newType)}`(id)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;", connection)
                .ExecuteNonQueryAsync();

            // 3. Add slot column to units table (nullable, unique)
            try
            {
                await new MySqlCommand($@"
                    ALTER TABLE units
                    ADD COLUMN `{EscapeIdentifier(newType + "_id")}` INT NULL DEFAULT NULL,
                    ADD UNIQUE KEY `uq_{newType}_id` (`{EscapeIdentifier(newType + "_id")}`);",
                    connection)
                    .ExecuteNonQueryAsync();
            }
            catch (MySqlException ex) when (ex.Number == 1060)
            {
                // Column already exists — safe to ignore
            }

            // 4. Register in type_peri (iscoretype = 0 = dynamic/deletable)
            await new MySqlCommand(@"
                INSERT INTO type_peri (type, display_name, iscoretype)
                VALUES (@type, @display, 0)", connection)
            {
                Parameters =
                {
                    new MySqlParameter("@type",    newType),
                    new MySqlParameter("@display", dto.Type.Trim()),
                }
            }.ExecuteNonQueryAsync();

            await LogActivity(connection, "INSERT",
                $"New category created: {newType.ToUpper()} (item table + mapping table + units slot)");
        }

        // ── Resolve status ────────────────────────────────────────────────────
        var statusCmd = new MySqlCommand(
            "SELECT id FROM status WHERE LOWER(status) = LOWER(@status)", connection);
        statusCmd.Parameters.AddWithValue("@status", dto.Status);
        var statusId = await statusCmd.ExecuteScalarAsync();
        if (statusId == null) return BadRequest("Invalid status");

        // ── Resolve building ──────────────────────────────────────────────────
        int? buildingId = dto.BuildingId;
        if (buildingId == null && !string.IsNullOrWhiteSpace(dto.NewBuilding))
        {
            var buildingCmd = new MySqlCommand(
                "INSERT INTO building (name) VALUES (@name); SELECT LAST_INSERT_ID();", connection);
            buildingCmd.Parameters.AddWithValue("@name", dto.NewBuilding.Trim());
            buildingId = Convert.ToInt32(await buildingCmd.ExecuteScalarAsync());
            await LogActivity(connection, "INSERT", $"Building added: {dto.NewBuilding}");
        }

        // ── Resolve room ──────────────────────────────────────────────────────
        int? roomId = dto.RoomId;
        if (roomId == null && !string.IsNullOrWhiteSpace(dto.NewRoom))
        {
            var roomCmd = new MySqlCommand(
                "INSERT INTO room (name) VALUES (@name); SELECT LAST_INSERT_ID();", connection);
            roomCmd.Parameters.AddWithValue("@name", dto.NewRoom.Trim());
            roomId = Convert.ToInt32(await roomCmd.ExecuteScalarAsync());
            await LogActivity(connection, "INSERT", $"Room added: {dto.NewRoom}");
        }

        // ── Resolve loc ───────────────────────────────────────────────────────
        int? locId = null;
        if (buildingId.HasValue && roomId.HasValue)
        {
            var locCheck = new MySqlCommand(
                "SELECT id FROM loc WHERE buildingid = @b AND roomid = @r LIMIT 1", connection);
            locCheck.Parameters.AddWithValue("@b", buildingId.Value);
            locCheck.Parameters.AddWithValue("@r", roomId.Value);
            var existingLoc = await locCheck.ExecuteScalarAsync();

            if (existingLoc != null)
                locId = Convert.ToInt32(existingLoc);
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

        // ── Resolve from ──────────────────────────────────────────────────────
        int? fromId = dto.FromId;
        if (fromId == null && !string.IsNullOrWhiteSpace(dto.NewFrom))
        {
            var newFromCmd = new MySqlCommand(
                "INSERT INTO `from` (source) VALUES (@source); SELECT LAST_INSERT_ID();", connection);
            newFromCmd.Parameters.AddWithValue("@source", dto.NewFrom.Trim());
            fromId = Convert.ToInt32(await newFromCmd.ExecuteScalarAsync());
            await LogActivity(connection, "INSERT", $"New source added: {dto.NewFrom}");
        }

        // ── Insert item ───────────────────────────────────────────────────────
        var insertCmd = new MySqlCommand($@"
            INSERT INTO `{EscapeIdentifier(newType)}` (tag, serialno, status_id, `from`, locid)
            VALUES (@tag, @serial, @statusId, @fromId, @locId)", connection);

        insertCmd.Parameters.AddWithValue("@tag",      dto.Tag);
        insertCmd.Parameters.AddWithValue("@serial",   string.IsNullOrEmpty(dto.Serial) ? DBNull.Value : dto.Serial);
        insertCmd.Parameters.AddWithValue("@statusId", statusId);
        insertCmd.Parameters.AddWithValue("@fromId",   fromId.HasValue ? fromId.Value : DBNull.Value);
        insertCmd.Parameters.AddWithValue("@locId",    locId.HasValue  ? locId.Value  : DBNull.Value);

        await insertCmd.ExecuteNonQueryAsync();

        await LogActivity(connection, "INSERT", $"{newType.ToUpper()} item added (Tag: {dto.Tag})");

        return Ok(new { message = "Item added successfully." });
    }
}

public class AddItemDto
{
    public string  Type        { get; set; } = "";
    public string  Tag         { get; set; } = "";
    public string? Serial      { get; set; }
    public string  Status      { get; set; } = "";
    public int?    FromId      { get; set; }
    public int?    BuildingId  { get; set; }
    public string? NewBuilding { get; set; }
    public int?    RoomId      { get; set; }
    public string? NewRoom     { get; set; }
    public string? NewType     { get; set; }
    public string? NewFrom     { get; set; }
}