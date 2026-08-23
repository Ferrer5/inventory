using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System.Security.Cryptography;
using System.Text;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/ai")]
[Produces("application/json")]
public class AiController : Controller
{
    private const int MaxLimit = 1000;

    private readonly string? _connStr;
    private readonly string? _apiKey;

    public AiController(IConfiguration configuration)
    {
        _connStr = configuration.GetConnectionString("DefaultConnection");
        _apiKey = configuration["AI_API_KEY"];
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            context.Result = StatusCode(503, new { message = "AI_API_KEY is not configured on the server." });
            return;
        }

        var provided = context.HttpContext.Request.Headers["X-API-Key"].FirstOrDefault();
        var expected = Encoding.UTF8.GetBytes(_apiKey);
        var actual = Encoding.UTF8.GetBytes(provided ?? string.Empty);

        if (actual.Length != expected.Length || !CryptographicOperations.FixedTimeEquals(actual, expected))
        {
            context.Result = Unauthorized(new { message = "Invalid or missing X-API-Key header." });
        }
    }

    private async Task<MySqlConnection> OpenConnectionAsync()
    {
        var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();
        return connection;
    }

    private async Task<List<(string type, string displayName)>> LoadTypesAsync(MySqlConnection connection)
    {
        var types = new List<(string, string)>();
        using var cmd = new MySqlCommand(
            "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE type IS NOT NULL AND type <> '' ORDER BY id",
            connection);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            types.Add((reader.GetString(0), reader.GetString(1)));
        return types;
    }

    private async Task<HashSet<string>> LoadExistingTablesAsync(MySqlConnection connection)
    {
        var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var cmd = new MySqlCommand(@"
            SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE = 'BASE TABLE'", connection);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            tables.Add(reader.GetString(0));
        return tables;
    }

    internal static string EscapeIdentifier(string value) => value.Replace("`", "``");

    internal static bool IsValidIdentifier(string value) =>
        System.Text.RegularExpressions.Regex.IsMatch(value, @"^[a-z0-9_]+$");

    internal static int ClampLimit(int? limit, int fallback) =>
        limit is > 0 ? Math.Min(limit.Value, MaxLimit) : fallback;

    private const string ItemSelectSql = @"
        SELECT p.id, p.tag, p.serialno AS serial, s.status,
               b.name AS building, r.name AS room, f.source AS `from`,
               p.status_id, p.locid, p.`from` AS from_id
        FROM `{0}` p
        LEFT JOIN status s ON p.status_id = s.id
        LEFT JOIN loc l    ON p.locid     = l.id
        LEFT JOIN building b ON l.buildingid = b.id
        LEFT JOIN room r     ON l.roomid     = r.id
        LEFT JOIN `from` f   ON p.`from`     = f.id";

    private static object ReadItem(MySqlDataReader reader) => new
    {
        id         = Convert.ToInt32(reader["id"]),
        tag        = reader["tag"]?.ToString(),
        serial     = reader["serial"]?.ToString(),
        status_id  = reader.IsDBNull(reader.GetOrdinal("status_id")) ? (int?)null : Convert.ToInt32(reader["status_id"]),
        status     = reader["status"]?.ToString(),
        locid      = reader.IsDBNull(reader.GetOrdinal("locid")) ? (int?)null : Convert.ToInt32(reader["locid"]),
        building   = reader["building"]?.ToString(),
        room       = reader["room"]?.ToString(),
        from_id    = reader.IsDBNull(reader.GetOrdinal("from_id")) ? (int?)null : Convert.ToInt32(reader["from_id"]),
        from       = reader["from"]?.ToString()
    };

    [HttpGet]
    public IActionResult Index()
    {
        return Ok(new
        {
            service = "SMART inventory data API",
            auth = "Send the API key in the X-API-Key header.",
            read_only = true,
            endpoints = new object[]
            {
                new { method = "GET", path = "/api/ai/types", description = "Equipment categories from type_peri." },
                new { method = "GET", path = "/api/ai/inventory", description = "All equipment items across every category, with status/location/source names resolved." },
                new { method = "GET", path = "/api/ai/inventory/{type}", description = "Items of one category (e.g. monitor, keyboard). Case-insensitive." },
                new { method = "GET", path = "/api/ai/borrowlist", description = "Borrowable catalog with available quantities per category." },
                new { method = "GET", path = "/api/ai/borrow?status=&limit=", description = "Borrow requests with student/item/status names. Optional status filter (name or id)." },
                new { method = "GET", path = "/api/ai/records?limit=", description = "Borrow transaction records with assigned item tags." },
                new { method = "GET", path = "/api/ai/students?q=&limit=", description = "Student directory search by id, name, or email. No credentials included." },
                new { method = "GET", path = "/api/ai/stats", description = "Item counts per category grouped by status." },
                new { method = "GET", path = "/api/ai/activity?limit=", description = "Recent audit log entries, newest first." },
                new { method = "GET", path = "/api/ai/lookups", description = "Id-to-name mappings: equipment statuses, borrow statuses, sources, buildings, rooms." }
            }
        });
    }

    [HttpGet("types")]
    public async Task<IActionResult> GetTypes()
    {
        try
        {
            using var connection = await OpenConnectionAsync();

            var types = new List<object>();
            using (var cmd = new MySqlCommand(
                "SELECT id, type, COALESCE(display_name, type) AS display_name, iscoretype FROM type_peri WHERE type IS NOT NULL ORDER BY id",
                connection))
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    types.Add(new
                    {
                        id           = Convert.ToInt32(reader["id"]),
                        name         = reader["type"].ToString(),
                        display_name = reader["display_name"].ToString(),
                        is_core      = Convert.ToInt32(reader["iscoretype"]) == 1
                    });

            return Ok(types);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> GetInventory()
    {
        try
        {
            using var connection = await OpenConnectionAsync();
            var types = await LoadTypesAsync(connection);
            var existingTables = await LoadExistingTablesAsync(connection);

            var items = new List<object>();
            foreach (var (type, displayName) in types)
            {
                if (!IsValidIdentifier(type.ToLower()) || !existingTables.Contains(type))
                    continue;

                using var cmd = new MySqlCommand(string.Format(ItemSelectSql, "`" + EscapeIdentifier(type) + "`"), connection);
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    items.Add(new
                    {
                        type_key   = type,
                        category   = displayName,
                        item       = ReadItem(reader)
                    });
            }

            return Ok(items);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }

    [HttpGet("inventory/{type}")]
    public async Task<IActionResult> GetInventoryByType(string type)
    {
        try
        {
            using var connection = await OpenConnectionAsync();

            var resolveCmd = new MySqlCommand(
                "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE LOWER(type) = LOWER(@t) OR LOWER(display_name) = LOWER(@t) LIMIT 1",
                connection);
            resolveCmd.Parameters.AddWithValue("@t", type);
            string? resolvedType = null;
            string? displayName = null;
            using (var reader = await resolveCmd.ExecuteReaderAsync())
                if (await reader.ReadAsync())
                {
                    resolvedType = reader.GetString(0);
                    displayName = reader.GetString(1);
                }

            if (resolvedType == null)
                return NotFound(new { message = $"Unknown equipment type '{type}'." });

            resolvedType = resolvedType.ToLower();
            if (!IsValidIdentifier(resolvedType))
                return BadRequest(new { message = "Invalid type name." });

            var tables = await LoadExistingTablesAsync(connection);
            if (!tables.Contains(resolvedType))
                return NotFound(new { message = $"No table exists for equipment type '{resolvedType}'." });

            var items = new List<object>();
            using (var cmd = new MySqlCommand(string.Format(ItemSelectSql, "`" + EscapeIdentifier(resolvedType) + "`") + " ORDER BY p.tag", connection))
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    items.Add(ReadItem(reader));

            return Ok(new { type = resolvedType, display_name = displayName, count = items.Count, items });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }

    [HttpGet("borrowlist")]
    public async Task<IActionResult> GetBorrowList()
    {
        try
        {
            using var connection = await OpenConnectionAsync();

            var items = new List<object>();
            using (var cmd = new MySqlCommand(@"
                SELECT id, name, display_name, quantity, availability
                FROM borrowlist ORDER BY id", connection))
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    items.Add(new
                    {
                        id           = Convert.ToInt32(reader["id"]),
                        name         = reader["name"].ToString(),
                        display_name = reader["display_name"]?.ToString(),
                        quantity     = Convert.ToInt32(reader["quantity"]),
                        available    = Convert.ToInt32(reader["availability"]) == 1
                    });

            return Ok(items);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }

    [HttpGet("borrow")]
    public async Task<IActionResult> GetBorrowRequests([FromQuery] string? status, [FromQuery] int? limit)
    {
        try
        {
            using var connection = await OpenConnectionAsync();

            var where = string.IsNullOrWhiteSpace(status) ? "" : @"
                WHERE LOWER(bs.sts) = LOWER(@status) OR CAST(b.borrowstatus AS CHAR) = @status";

            using var cmd = new MySqlCommand($@"
                SELECT b.id, b.studentid,
                       CONCAT_WS(' ', si.studentfname, si.studentlname) AS student,
                       bl.name AS item_type, bl.display_name AS item,
                       b.quantity, b.borrowstatus AS status_id, bs.sts AS status,
                       b.datecreated, b.duedate
                FROM borrow b
                LEFT JOIN studentinfo si ON b.studentid = si.studentid
                LEFT JOIN borrowlist bl  ON b.item_id = bl.id
                LEFT JOIN bstatus bs     ON b.borrowstatus = bs.id
                {where}
                ORDER BY b.datecreated DESC
                LIMIT @limit", connection);

            if (!string.IsNullOrWhiteSpace(status))
                cmd.Parameters.AddWithValue("@status", status.Trim());
            cmd.Parameters.AddWithValue("@limit", ClampLimit(limit, 200));

            var rows = new List<object>();
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    rows.Add(new
                    {
                        id         = Convert.ToInt32(reader["id"]),
                        student_id = Convert.ToInt32(reader["studentid"]),
                        student    = reader["student"]?.ToString(),
                        item_type  = reader["item_type"]?.ToString(),
                        item       = reader["item"]?.ToString(),
                        quantity   = Convert.ToInt32(reader["quantity"]),
                        status_id  = Convert.ToInt32(reader["status_id"]),
                        status     = reader["status"]?.ToString(),
                        created    = reader.IsDBNull(reader.GetOrdinal("datecreated")) ? null : reader["datecreated"],
                        due_date   = reader.IsDBNull(reader.GetOrdinal("duedate")) ? null : reader["duedate"]
                    });

            return Ok(rows);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }

    [HttpGet("records")]
    public async Task<IActionResult> GetRecords([FromQuery] int? limit)
    {
        try
        {
            using var connection = await OpenConnectionAsync();

            using var cmd = new MySqlCommand(@"
                SELECT r.id, r.borrowid, r.dateissued, r.datereturned, r.releasedby,
                       ri.table_name AS item_type, ri.item_id, ri.tag
                FROM record r
                LEFT JOIN recorditem ri ON ri.record_id = r.id
                ORDER BY r.dateissued DESC
                LIMIT @limit", connection);
            cmd.Parameters.AddWithValue("@limit", ClampLimit(limit, 200));

            var rows = new List<object>();
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    rows.Add(new
                    {
                        record_id     = Convert.ToInt32(reader["id"]),
                        borrow_id     = reader.IsDBNull(reader.GetOrdinal("borrowid")) ? (int?)null : Convert.ToInt32(reader["borrowid"]),
                        issued        = reader.IsDBNull(reader.GetOrdinal("dateissued")) ? null : reader["dateissued"],
                        returned      = reader.IsDBNull(reader.GetOrdinal("datereturned")) ? null : reader["datereturned"],
                        released_by   = reader["releasedby"]?.ToString(),
                        item_type     = reader["item_type"]?.ToString(),
                        item_id       = reader.IsDBNull(reader.GetOrdinal("item_id")) ? (int?)null : Convert.ToInt32(reader["item_id"]),
                        tag           = reader["tag"]?.ToString()
                    });

            return Ok(rows);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }

    [HttpGet("students")]
    public async Task<IActionResult> GetStudents([FromQuery] string? q, [FromQuery] int? limit)
    {
        try
        {
            using var connection = await OpenConnectionAsync();

            var where = string.IsNullOrWhiteSpace(q) ? "" : @"
                WHERE CONCAT(si.studentfname, ' ', si.studentlname) LIKE @term
                   OR si.email LIKE @term
                   OR CAST(si.studentid AS CHAR) LIKE @term";

            using var cmd = new MySqlCommand($@"
                SELECT si.studentid, si.studentfname, si.studentmname, si.studentlname,
                       si.email, si.mobilenum, y.yearandsection
                FROM studentinfo si
                LEFT JOIN yands y ON si.yearandsection = y.id
                {where}
                ORDER BY si.studentid
                LIMIT @limit", connection);

            if (!string.IsNullOrWhiteSpace(q))
                cmd.Parameters.AddWithValue("@term", "%" + q.Trim() + "%");
            cmd.Parameters.AddWithValue("@limit", ClampLimit(limit, 200));

            var rows = new List<object>();
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    rows.Add(new
                    {
                        student_id      = Convert.ToInt32(reader["studentid"]),
                        first_name      = reader["studentfname"]?.ToString(),
                        middle_name     = reader["studentmname"]?.ToString(),
                        last_name       = reader["studentlname"]?.ToString(),
                        email           = reader["email"]?.ToString(),
                        mobile          = reader["mobilenum"]?.ToString(),
                        year_and_section = reader["yearandsection"]?.ToString()
                    });

            return Ok(rows);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        try
        {
            using var connection = await OpenConnectionAsync();
            var types = await LoadTypesAsync(connection);
            var existingTables = await LoadExistingTablesAsync(connection);

            var stats = new Dictionary<string, object>();
            foreach (var (type, displayName) in types)
            {
                if (!IsValidIdentifier(type.ToLower()) || !existingTables.Contains(type))
                    continue;

                var byStatus = new Dictionary<string, int>();
                using (var cmd = new MySqlCommand($@"
                    SELECT COALESCE(s.status, 'unknown') AS status, COUNT(*) AS cnt
                    FROM `{EscapeIdentifier(type)}` p
                    LEFT JOIN status s ON p.status_id = s.id
                    GROUP BY s.status", connection))
                using (var reader = await cmd.ExecuteReaderAsync())
                    while (await reader.ReadAsync())
                        byStatus[Convert.ToString(reader["status"]) ?? "unknown"] = Convert.ToInt32(reader["cnt"]);

                stats[type] = new { display_name = displayName, total = byStatus.Values.Sum(), by_status = byStatus };
            }

            return Ok(stats);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }

    [HttpGet("activity")]
    public async Task<IActionResult> GetActivity([FromQuery] int? limit)
    {
        try
        {
            using var connection = await OpenConnectionAsync();

            using var cmd = new MySqlCommand(@"
                SELECT id, description, action,
                       DATE_FORMAT(time, '%Y-%m-%d %H:%i:%s') AS logged_at
                FROM activity_log
                ORDER BY time DESC, id DESC
                LIMIT @limit", connection);
            cmd.Parameters.AddWithValue("@limit", ClampLimit(limit, 100));

            var rows = new List<object>();
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    rows.Add(new
                    {
                        id          = Convert.ToInt32(reader["id"]),
                        description = reader["description"]?.ToString(),
                        action      = reader["action"]?.ToString(),
                        logged_at   = reader["logged_at"].ToString()
                    });

            return Ok(rows);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }

    [HttpGet("lookups")]
    public async Task<IActionResult> GetLookups()
    {
        try
        {
            using var connection = await OpenConnectionAsync();

            var equipmentStatuses = new List<object>();
            using (var cmd = new MySqlCommand("SELECT id, status FROM status ORDER BY id", connection))
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    equipmentStatuses.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["status"]?.ToString() });

            var borrowStatuses = new List<object>();
            using (var cmd = new MySqlCommand("SELECT id, sts FROM bstatus ORDER BY id", connection))
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    borrowStatuses.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["sts"]?.ToString() });

            var sources = new List<object>();
            using (var cmd = new MySqlCommand("SELECT id, source FROM `from` ORDER BY id", connection))
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    sources.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["source"]?.ToString() });

            var buildings = new List<object>();
            using (var cmd = new MySqlCommand("SELECT id, name FROM building ORDER BY id", connection))
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    buildings.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["name"]?.ToString() });

            var rooms = new List<object>();
            using (var cmd = new MySqlCommand("SELECT id, name FROM room ORDER BY id", connection))
            using (var reader = await cmd.ExecuteReaderAsync())
                while (await reader.ReadAsync())
                    rooms.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["name"]?.ToString() });

            return Ok(new
            {
                equipment_statuses = equipmentStatuses,
                borrow_statuses    = borrowStatuses,
                sources,
                buildings,
                rooms
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error: " + ex.Message });
        }
    }
}
