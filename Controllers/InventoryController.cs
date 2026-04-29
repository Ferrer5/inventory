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

    // 3. Detect peri FK types on peripernalia (e.g. avrs_id, lan_id, hdmi_id, powercord_id)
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

    // 4. Build UNION ALL
    // building/room: COALESCE(unit's locid location, item's own locid location)
    // from: always from the item itself (p.from), never overridden
    var unionParts = typeNames.Select(t =>
    {
        string unitIdSubquery, buildingExpr, roomExpr;

        if (directTypes.Contains(t.type))
        {
            unitIdSubquery = $@"(SELECT u.id FROM units u WHERE u.{t.type}_id = p.id LIMIT 1)";
            buildingExpr   = $@"COALESCE(
                                (SELECT l.building FROM units u JOIN locations l ON u.locid = l.id WHERE u.{t.type}_id = p.id LIMIT 1),
                                (SELECT l.building FROM locations l WHERE l.id = p.locid))";
            roomExpr       = $@"COALESCE(
                                (SELECT l.room FROM units u JOIN locations l ON u.locid = l.id WHERE u.{t.type}_id = p.id LIMIT 1),
                                (SELECT l.room FROM locations l WHERE l.id = p.locid))";
        }
        else if (periTypes.Contains(t.type))
        {
            unitIdSubquery = $@"(SELECT u.id FROM units u JOIN peripernalia pr ON u.peri_id = pr.id WHERE pr.{t.type}_id = p.id LIMIT 1)";
            buildingExpr   = $@"COALESCE(
                                (SELECT l.building FROM units u JOIN peripernalia pr ON u.peri_id = pr.id JOIN locations l ON u.locid = l.id WHERE pr.{t.type}_id = p.id LIMIT 1),
                                (SELECT l.building FROM locations l WHERE l.id = p.locid))";
            roomExpr       = $@"COALESCE(
                                (SELECT l.room FROM units u JOIN peripernalia pr ON u.peri_id = pr.id JOIN locations l ON u.locid = l.id WHERE pr.{t.type}_id = p.id LIMIT 1),
                                (SELECT l.room FROM locations l WHERE l.id = p.locid))";
        }
        else
        {
            unitIdSubquery = "NULL";
            buildingExpr   = "(SELECT l.building FROM locations l WHERE l.id = p.locid)";
            roomExpr       = "(SELECT l.room FROM locations l WHERE l.id = p.locid)";
        }

        return $@"
            SELECT
                p.id              AS id,
                '{t.displayName}' AS category,
                '{t.type}'        AS type_key,
                p.tag,
                p.serialno        AS serial,
                s.status          AS status,
                {unitIdSubquery}  AS unit_no,
                {buildingExpr}    AS building,
                {roomExpr}        AS room,
                p.`from`          AS `from`
            FROM `{t.type}` p
            LEFT JOIN status s ON p.status_id = s.id";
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
            building = reader["building"]?.ToString(),
            room     = reader["room"]?.ToString(),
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

        var insertCmd = new MySqlCommand($@"
            INSERT INTO `{dto.Type.ToLower()}` (tag, serialno, status_id)
            VALUES (@tag, @serial, @statusId)", connection);
        insertCmd.Parameters.AddWithValue("@tag", dto.Tag);
        insertCmd.Parameters.AddWithValue("@serial", string.IsNullOrEmpty(dto.Serial) ? DBNull.Value : dto.Serial);
        insertCmd.Parameters.AddWithValue("@statusId", statusId);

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
    public string Type    { get; set; } = "";
    public string Tag     { get; set; } = "";
    public string? Serial { get; set; }
    public string Status  { get; set; } = "";
}


