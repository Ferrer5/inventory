using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using inventoryweb.Models;

namespace inventoryweb.Controllers
{
    public class DashboardController : Controller
    {
        private readonly string _connectionString;

        public DashboardController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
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
        ORDER BY time DESC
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
        public IActionResult GetStats()
        {
            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            int total = 0, operational = 0, nonOperational = 0, defectsToday = 0;

            string dynamicSql;

            using (var cmd = new MySqlCommand(@"
                SELECT GROUP_CONCAT(CONCAT('(SELECT COUNT(*) FROM `', type, '`)') SEPARATOR ' + ')
                FROM type_peri WHERE type IS NOT NULL;
            ", conn))
            {
                var result = cmd.ExecuteScalar()?.ToString();
                dynamicSql = string.IsNullOrEmpty(result) ? "SELECT 0" : $"SELECT {result}";
            }

            using (var cmd = new MySqlCommand(dynamicSql, conn))
                total = Convert.ToInt32(cmd.ExecuteScalar());

            using (var cmd = new MySqlCommand(@"
                SELECT GROUP_CONCAT(CONCAT('(SELECT COUNT(*) FROM `', type, '` WHERE status_id = 1)') SEPARATOR ' + ')
                FROM type_peri WHERE type IS NOT NULL;
            ", conn))
            {
                var result = cmd.ExecuteScalar()?.ToString();
                dynamicSql = string.IsNullOrEmpty(result) ? "SELECT 0" : $"SELECT {result}";
            }

            using (var cmd = new MySqlCommand(dynamicSql, conn))
                operational = Convert.ToInt32(cmd.ExecuteScalar());

            using (var cmd = new MySqlCommand(@"
                SELECT GROUP_CONCAT(CONCAT('(SELECT COUNT(*) FROM `', type, '` WHERE status_id = 2)') SEPARATOR ' + ')
                FROM type_peri WHERE type IS NOT NULL;
            ", conn))
            {
                var result = cmd.ExecuteScalar()?.ToString();
                dynamicSql = string.IsNullOrEmpty(result) ? "SELECT 0" : $"SELECT {result}";
            }

            using (var cmd = new MySqlCommand(dynamicSql, conn))
                nonOperational = Convert.ToInt32(cmd.ExecuteScalar());

            using (var cmd = new MySqlCommand(@"
                SELECT GROUP_CONCAT(CONCAT('(SELECT COUNT(*) FROM `', type, '` WHERE status_id = 3)') SEPARATOR ' + ')
                FROM type_peri WHERE type IS NOT NULL;
            ", conn))
            {
                var result = cmd.ExecuteScalar()?.ToString();
                dynamicSql = string.IsNullOrEmpty(result) ? "SELECT 0" : $"SELECT {result}";
            }

            using (var cmd = new MySqlCommand(dynamicSql, conn))
                defectsToday = Convert.ToInt32(cmd.ExecuteScalar());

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
        // BUILDINGS
        // ─────────────────────────────
        [HttpGet]
        public IActionResult GetBuildings()
        {
            var list = new List<object>();

            using var conn = new MySqlConnection(_connectionString);
            using var cmd = new MySqlCommand("SELECT id, building_name FROM building", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new
                {
                    id = Convert.ToInt32(reader["id"]),
                    name = reader["building_name"].ToString()
                });
            }

            return Json(list);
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