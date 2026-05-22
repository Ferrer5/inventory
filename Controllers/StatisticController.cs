using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace inventoryweb.Controllers
{
    public class StatisticsController : Controller
    {
        private readonly string _connectionString;
 
        public StatisticsController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        }

        public IActionResult Index() => View();

        // ─────────────────────────────
        // GET STATISTICS DATA
        // ─────────────────────────────
        [HttpGet]
        public IActionResult GetStatistics()
        {
            var result = new List<object>();

            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            // 1. Fetch all types from type_peri
            var types = new List<(string TableName, string DisplayName)>();
            using (var cmd = new MySqlCommand("SELECT type, display_name FROM type_peri WHERE type IS NOT NULL", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var tableName   = reader["type"].ToString() ?? "";
                    var displayName = reader["display_name"].ToString() ?? tableName;
                    if (!string.IsNullOrWhiteSpace(tableName))
                        types.Add((tableName, displayName));
                }
            }

            // 2. Fetch all statuses
            var statuses = new List<(int Id, string Name)>();
            using (var cmd = new MySqlCommand("SELECT id, status FROM status ORDER BY id", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                    statuses.Add((Convert.ToInt32(reader["id"]), reader["status"].ToString() ?? ""));
            }

            // 3. Fetch all sources
            var sources = new List<(int Id, string Name)>();
            using (var cmd = new MySqlCommand("SELECT id, source FROM `from` ORDER BY id", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                    sources.Add((Convert.ToInt32(reader["id"]), reader["source"].ToString() ?? ""));
            }

            // 4. For each type, query status counts + source counts
            foreach (var (tableName, displayName) in types)
            {
                // Whitelist validation — only allow alphanumeric + underscore
                if (!System.Text.RegularExpressions.Regex.IsMatch(tableName, @"^[a-zA-Z0-9_]+$"))
                    continue;

                // Status counts
                var statusCounts = statuses.ToDictionary(s => s.Name, s => 0);
                using (var cmd = new MySqlCommand($@"
                    SELECT st.status, COUNT(*) AS cnt
                    FROM `{tableName}` t
                    INNER JOIN `status` st ON st.id = t.status_id
                    GROUP BY st.id, st.status", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var key = reader["status"].ToString() ?? "";
                        if (statusCounts.ContainsKey(key))
                            statusCounts[key] = Convert.ToInt32(reader["cnt"]);
                    }
                }

                // Source counts
                var sourceCounts = sources.ToDictionary(s => s.Name, s => 0);
                using (var cmd = new MySqlCommand($@"
                    SELECT f.source, COUNT(*) AS cnt
                    FROM `{tableName}` t
                    INNER JOIN `from` f ON f.id = t.`from`
                    GROUP BY f.id, f.source", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var key = reader["source"].ToString() ?? "";
                        if (sourceCounts.ContainsKey(key))
                            sourceCounts[key] = Convert.ToInt32(reader["cnt"]);
                    }
                }

                var total = statusCounts.Values.Sum();

                result.Add(new
                {
                    tableName,
                    displayName,
                    total,
                    statusCounts,
                    sourceCounts
                });
            }

            return Json(new
            {
                cards    = result,
                statuses = statuses.Select(s => s.Name).ToList(),
                sources  = sources.Select(s => s.Name).ToList()
            });
        }
    

        // ─────────────────────────────
        // GET PC-SETS (from `units` table)
        // ─────────────────────────────
        [HttpGet]
        public IActionResult GetPcSets()
        {
            using var conn = new MySqlConnection(_connectionString);
            conn.Open();
    
            var statuses = new List<(int Id, string Name)>();
            using (var cmd = new MySqlCommand("SELECT id, status FROM status ORDER BY id", conn))
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                    statuses.Add((Convert.ToInt32(reader["id"]), reader["status"].ToString() ?? ""));
    
            var sources = new List<(int Id, string Name)>();
            using (var cmd = new MySqlCommand("SELECT id, source FROM `from` ORDER BY id", conn))
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                    sources.Add((Convert.ToInt32(reader["id"]), reader["source"].ToString() ?? ""));
    
            var statusCounts = statuses.ToDictionary(s => s.Name, s => 0);
            using (var cmd = new MySqlCommand(@"
                SELECT st.status, COUNT(*) AS cnt
                FROM `units` t
                INNER JOIN `status` st ON st.id = t.status_id
                GROUP BY st.id, st.status", conn))
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                {
                    var key = reader["status"].ToString() ?? "";
                    if (statusCounts.ContainsKey(key))
                        statusCounts[key] = Convert.ToInt32(reader["cnt"]);
                }
    
            var sourceCounts = sources.ToDictionary(s => s.Name, s => 0);
            using (var cmd = new MySqlCommand(@"
                SELECT f.source, COUNT(*) AS cnt
                FROM `units` t
                INNER JOIN `from` f ON f.id = t.`from`
                GROUP BY f.id, f.source", conn))
            using (var reader = cmd.ExecuteReader())
                while (reader.Read())
                {
                    var key = reader["source"].ToString() ?? "";
                    if (sourceCounts.ContainsKey(key))
                        sourceCounts[key] = Convert.ToInt32(reader["cnt"]);
                }
    
            var total = statusCounts.Values.Sum();
    
            return Json(new
            {
                card = new {
                    tableName   = "units",
                    displayName = "PC-Sets",
                    total,
                    statusCounts,
                    sourceCounts
                },
                statuses = statuses.Select(s => s.Name).ToList(),
                sources  = sources.Select(s => s.Name).ToList()
            });
        }
    }
}