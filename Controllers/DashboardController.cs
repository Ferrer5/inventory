using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using inventoryweb.Models;

namespace inventoryweb.Controllers
{
    public class DashboardController : Controller
    {
        private readonly string _connectionString;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(
            IConfiguration configuration,
            ILogger<DashboardController> logger)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            _logger = logger;
        }

        public IActionResult Index() => View();

        // ─────────────────────────────
        // ACTIVITY LOG
        // ─────────────────────────────
       
       [HttpGet]
public IActionResult GetActivityLog()
{
    var list = new List<object>();

    using var conn = new MySqlConnection(_connectionString);
    using var cmd = new MySqlCommand(@"
        SELECT 
            id,
            description,
            action,
            DATE_FORMAT(time, '%H:%i') AS time,
            DATE_FORMAT(time, '%m-%d-%Y') AS date,
            DAYNAME(time) AS day
        FROM activity_log
        ORDER BY time ASC
        LIMIT 50
    ", conn);

    conn.Open();
    using var reader = cmd.ExecuteReader();

    while (reader.Read())
    {
        list.Add(new
        {
            time = reader["time"].ToString(),
            date = reader["date"].ToString(),
            day = reader["day"].ToString(),
            description = reader["description"].ToString(),
            action = reader["action"].ToString()
        });
    }

    return Json(list);
}
        // ─────────────────────────────
        // STATS
        // ─────────────────────────────
        [HttpGet]
        public IActionResult GetStats()
        {
            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            var tableNames = new List<string>();
            using (var cmd = new MySqlCommand(@"
                SELECT DISTINCT tp.type
                FROM type_peri tp
                INNER JOIN information_schema.tables t
                    ON t.table_schema = DATABASE()
                   AND t.table_name = tp.type
                   AND t.table_type = 'BASE TABLE'
                INNER JOIN information_schema.columns c
                    ON c.table_schema = t.table_schema
                   AND c.table_name = t.table_name
                   AND c.column_name = 'status_id'
                WHERE tp.type IS NOT NULL
                  AND tp.type <> ''
                ORDER BY tp.type", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var tableName = reader["type"].ToString();
                    if (!string.IsNullOrWhiteSpace(tableName)
                        && tableName.Length <= 64
                        && System.Text.RegularExpressions.Regex.IsMatch(tableName, @"^[a-zA-Z0-9_]+$"))
                    {
                        tableNames.Add(tableName);
                    }
                }
            }

            int total = 0, operational = 0, nonOperational = 0;
            foreach (var tableName in tableNames)
            {
                try
                {
                    using var cmd = new MySqlCommand($@"
                        SELECT
                            COUNT(*) AS total,
                            COALESCE(SUM(CASE WHEN status_id = 1 THEN 1 ELSE 0 END), 0) AS operational,
                            COALESCE(SUM(CASE WHEN status_id = 2 THEN 1 ELSE 0 END), 0) AS non_operational
                        FROM `{tableName}`", conn);
                    using var reader = cmd.ExecuteReader();

                    if (reader.Read())
                    {
                        total += Convert.ToInt32(reader["total"]);
                        operational += Convert.ToInt32(reader["operational"]);
                        nonOperational += Convert.ToInt32(reader["non_operational"]);
                    }
                }
                catch (MySqlException ex)
                {
                    // A category can be removed while this request is running.
                    // Keep the remaining dashboard totals available in that case.
                    _logger.LogWarning(ex, "Skipping inventory table {TableName} while calculating dashboard statistics.", tableName);
                }
            }

            var defectsToday = 0;
            try
            {
                using var cmd = new MySqlCommand(@"
                    SELECT COUNT(*)
                    FROM defective_info
                    WHERE `date` >= CURRENT_DATE()
                      AND `date` < CURRENT_DATE() + INTERVAL 1 DAY", conn);
                defectsToday = Convert.ToInt32(cmd.ExecuteScalar());
            }
            catch (MySqlException ex)
            {
                _logger.LogWarning(ex, "Unable to calculate today's defect count.");
            }

            double uptime = total > 0 ? (double)operational / total * 100 : 0;

            return Json(new
            {
                total,
                operational,
                nonOperational,
                defectsToday,
                uptime
            });
        }

        // ─────────────────────────────
        // INVENTORY
        // ─────────────────────────────
        [HttpGet]
public IActionResult GetFullInventory()
{
    var list = new List<object>();

    using var conn = new MySqlConnection(_connectionString);

    using var cmd = new MySqlCommand(@"
        SELECT 
            b.building_name,
            r.room_name,
            u.type,
            u.tag,
            u.serial_number
        FROM (

            SELECT l.buildingid, l.roomid, 'Keyboard' AS type, k.tag, k.serial_number
            FROM keyboard k
            JOIN loc l ON k.locid = l.id

            UNION ALL

            SELECT l.buildingid, l.roomid, 'Mouse', m.tag, m.serial_number
            FROM mouse m
            JOIN loc l ON m.locid = l.id

            UNION ALL

            SELECT l.buildingid, l.roomid, 'Monitor', mo.tag, mo.serial_number
            FROM monitor mo
            JOIN loc l ON mo.locid = l.id

        ) u
        JOIN room r ON u.roomid = r.id
        JOIN building b ON u.buildingid = b.id
        ORDER BY b.building_name, r.room_name
    ", conn);

    conn.Open();
    using var reader = cmd.ExecuteReader();

    int counter = 1;

    while (reader.Read())
    {
        list.Add(new
        {
            no = counter++,
            building = reader["building_name"].ToString(),
            room = reader["room_name"].ToString(),
            type = reader["type"].ToString(),
            tag = reader["tag"].ToString(),
            serial = reader["serial_number"].ToString()
        });
    }

    return Json(list);
}




        // ─────────────────────────────
        // PENDING REQUESTS
        // ─────────────────────────────
        [HttpGet]
public IActionResult GetPendingRequests()
{
    var list = new List<object>();

    using var conn = new MySqlConnection(_connectionString);
    using var cmd = new MySqlCommand(@"
        SELECT
            b.id                                                        AS borrowId,
            COALESCE(
                CONCAT(si.studentfname, ' ', si.studentlname), 'Unknown'
            )                                                           AS displayName,
            COALESCE(bl.display_name, bl.name)                         AS item,
            COALESCE(b.quantity, 1)                                     AS quantity,
            DATE_FORMAT(b.datecreated, '%m-%d-%y')                      AS date,
            COALESCE(DATE_FORMAT(b.duedate, '%m-%d-%y'), '—')           AS deadline
        FROM borrow b
        JOIN  bstatus   bs ON b.borrowstatus = bs.id
        JOIN  borrowlist bl ON b.item_id     = bl.id
        LEFT JOIN studentinfo si ON b.studentid = si.studentid
        WHERE b.borrowstatus = 3
        ORDER BY b.datecreated DESC
        LIMIT 50
    ", conn);

    conn.Open();
    using var reader = cmd.ExecuteReader();

    while (reader.Read())
    {
        list.Add(new
        {
            borrowId    = Convert.ToInt32(reader["borrowId"]),
            displayName = reader["displayName"].ToString(),
            item        = reader["item"].ToString(),
            quantity    = Convert.ToInt32(reader["quantity"]),
            date        = reader["date"].ToString(),
            deadline    = reader["deadline"].ToString()
        });
    }

    return Json(list);
}

[HttpGet]
public IActionResult GetPendingReturns()
{
    var list = new List<object>();

    using var conn = new MySqlConnection(_connectionString);
    using var cmd = new MySqlCommand(@"
        SELECT
            b.id                                                        AS borrowId,
            COALESCE(
                CONCAT(si.studentfname, ' ', si.studentlname), 'Unknown'
            )                                                           AS displayName,
            COALESCE(bl.display_name, bl.name)                         AS item,
            COALESCE(b.quantity, 1)                                     AS quantity,
            DATE_FORMAT(b.datecreated, '%m-%d-%y')                      AS date,
            COALESCE(DATE_FORMAT(b.duedate, '%m-%d-%y'), '—')           AS deadline
        FROM borrow b
        JOIN  bstatus   bs ON b.borrowstatus = bs.id
        JOIN  borrowlist bl ON b.item_id     = bl.id
        LEFT JOIN studentinfo si ON b.studentid = si.studentid
        WHERE b.borrowstatus = 4
        ORDER BY b.datecreated DESC
        LIMIT 50
    ", conn);

    conn.Open();
    using var reader = cmd.ExecuteReader();

    while (reader.Read())
    {
        list.Add(new
        {
            borrowId    = Convert.ToInt32(reader["borrowId"]),
            displayName = reader["displayName"].ToString(),
            item        = reader["item"].ToString(),
            quantity    = Convert.ToInt32(reader["quantity"]),
            date        = reader["date"].ToString(),
            deadline    = reader["deadline"].ToString()
        });
    }

    return Json(list);
}
        // ─────────────────────────────
        // TEST CONNECTION
        // ─────────────────────────────
        [HttpGet]
        public IActionResult TestConnection()
        {
            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            using var cmd = new MySqlCommand("SELECT COUNT(*) FROM units", conn);
            var count = cmd.ExecuteScalar();

            return Json(new { success = true, units = count });
        }

        [HttpGet]
public IActionResult TestBorrowColumns()
{
    var results = new Dictionary<string, object>();

    using var conn = new MySqlConnection(_connectionString);
    conn.Open();

    // Check borrow columns
    using (var cmd = new MySqlCommand("DESCRIBE borrow", conn))
    {
        var cols = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) cols.Add(reader["Field"].ToString() ?? "");
        results["borrow_columns"] = cols;
    }

    // Check studentinfo columns
    using (var cmd = new MySqlCommand("DESCRIBE studentinfo", conn))
    {
        var cols = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) cols.Add(reader["Field"].ToString() ?? "");
        results["studentinfo_columns"] = cols;
    }

    // Check bstatus contents
    using (var cmd = new MySqlCommand("SELECT * FROM bstatus", conn))
    {
        var rows = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) rows.Add($"id={reader[0]}, status={reader[1]}");
        results["bstatus_rows"] = rows;
    }

    return Json(results);
}

[HttpGet]
public IActionResult TestBorrowList()
{
    using var conn = new MySqlConnection(_connectionString);
    conn.Open();
    using var cmd = new MySqlCommand("DESCRIBE borrowlist", conn);
    var cols = new List<string>();
    using var reader = cmd.ExecuteReader();
    while (reader.Read()) cols.Add(reader["Field"].ToString() ?? "");
    return Json(cols);
}

[HttpGet]
public IActionResult TestActivityLog()
{
    var results = new Dictionary<string, object>();

    using var conn = new MySqlConnection(_connectionString);
    conn.Open();

    try
    {
        using var cmd = new MySqlCommand("DESCRIBE activity_log", conn);
        var cols = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) cols.Add(reader["Field"].ToString() ?? "");
        results["columns"] = cols;
    }
    catch (Exception ex)
    {
        results["error"] = ex.Message;
    }

    return Json(results);
}
    }
}
