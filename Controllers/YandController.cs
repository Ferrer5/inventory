using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace inventoryweb.Controllers
{
    public class YandController : Controller
    {
        private readonly string _connectionString;

        public YandController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string not found.");
        }

        // GET all year & sections
        [HttpGet]
        public IActionResult GetAll()
        {
            var list = new List<object>();

            using var conn = new MySqlConnection(_connectionString);
            using var cmd = new MySqlCommand(@"
                SELECT y.id, y.yearandsection,
                       COUNT(s.studentid) AS student_count
                FROM yands y
                LEFT JOIN studentinfo s ON s.yearandsection = y.id
                GROUP BY y.id, y.yearandsection
                ORDER BY y.yearandsection
            ", conn);

            conn.Open();
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                list.Add(new
                {
                    id             = Convert.ToInt32(reader["id"]),
                    yearandsection = reader["yearandsection"].ToString(),
                    studentCount   = Convert.ToInt32(reader["student_count"])
                });
            }

            return Json(list);
        }

        // POST create
        [HttpPost]
        public IActionResult Create([FromBody] YandRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Yearandsection))
                return BadRequest(new { error = "Name is required." });

            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            // duplicate check
            using (var check = new MySqlCommand(
                "SELECT COUNT(*) FROM yands WHERE yearandsection = @v", conn))
            {
                check.Parameters.AddWithValue("@v", req.Yearandsection.Trim());
                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    return Conflict(new { error = "Year & section already exists." });
            }

            using var cmd = new MySqlCommand(
                "INSERT INTO yands (yearandsection) VALUES (@v); SELECT LAST_INSERT_ID();", conn);
            cmd.Parameters.AddWithValue("@v", req.Yearandsection.Trim());
            var newId = Convert.ToInt32(cmd.ExecuteScalar());

            LogActivity(conn, $"Year & Section '{req.Yearandsection.Trim()}' created", "INSERT");
            return Json(new { id = newId, yearandsection = req.Yearandsection.Trim(), studentCount = 0 });
        }

        // POST edit
        [HttpPost]
        public IActionResult Edit([FromBody] YandEditRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Yearandsection))
                return BadRequest(new { error = "Name is required." });

            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            // duplicate check (exclude self)
            using (var check = new MySqlCommand(
                "SELECT COUNT(*) FROM yands WHERE yearandsection = @v AND id != @id", conn))
            {
                check.Parameters.AddWithValue("@v", req.Yearandsection.Trim());
                check.Parameters.AddWithValue("@id", req.Id);
                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    return Conflict(new { error = "Year & section already exists." });
            }

            using var cmd = new MySqlCommand(
                "UPDATE yands SET yearandsection = @v WHERE id = @id", conn);
            cmd.Parameters.AddWithValue("@v", req.Yearandsection.Trim());
            cmd.Parameters.AddWithValue("@id", req.Id);
            cmd.ExecuteNonQuery();

            LogActivity(conn, $"Year & Section updated to '{req.Yearandsection.Trim()}'", "UPDATE");
            return Json(new { success = true });
        }

        // POST delete — reassign students to transferToId, then delete
        [HttpPost]
        public IActionResult Delete([FromBody] YandDeleteRequest req)
        {
            using var conn = new MySqlConnection(_connectionString);
            conn.Open();

            using var tx = conn.BeginTransaction();
            try
            {
                // get name for log
                string name = "";
                using (var nm = new MySqlCommand(
                    "SELECT yearandsection FROM yands WHERE id = @id", conn, tx))
                {
                    nm.Parameters.AddWithValue("@id", req.Id);
                    name = nm.ExecuteScalar()?.ToString() ?? "";
                }

                // reassign students if transferToId provided
                if (req.TransferToId.HasValue)
                {
                    using var reassign = new MySqlCommand(@"
                        UPDATE studentinfo
                        SET yearandsection = @newId
                        WHERE yearandsection = @oldId
                    ", conn, tx);
                    reassign.Parameters.AddWithValue("@newId", req.TransferToId.Value);
                    reassign.Parameters.AddWithValue("@oldId", req.Id);
                    reassign.ExecuteNonQuery();
                }

                using var del = new MySqlCommand(
                    "DELETE FROM yands WHERE id = @id", conn, tx);
                del.Parameters.AddWithValue("@id", req.Id);
                del.ExecuteNonQuery();

                tx.Commit();

                LogActivity(conn,
                    req.TransferToId.HasValue
                        ? $"Year & Section '{name}' deleted; students transferred to id {req.TransferToId}"
                        : $"Year & Section '{name}' deleted",
                    "DELETE");

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                tx.Rollback();
                return StatusCode(500, new { error = ex.Message });
            }
        }

        private void LogActivity(MySqlConnection conn, string description, string action)
        {
            try
            {
                using var cmd = new MySqlCommand(
                    "INSERT INTO activity_log (description, action, time) VALUES (@d, @a, NOW())", conn);
                cmd.Parameters.AddWithValue("@d", description);
                cmd.Parameters.AddWithValue("@a", action);
                cmd.ExecuteNonQuery();
            }
            catch { /* non-critical */ }
        }
    }

    public class YandRequest       { public string Yearandsection { get; set; } = ""; }
    public class YandEditRequest   { public int Id { get; set; } public string Yearandsection { get; set; } = ""; }
    public class YandDeleteRequest { public int Id { get; set; } public int? TransferToId { get; set; } }
}