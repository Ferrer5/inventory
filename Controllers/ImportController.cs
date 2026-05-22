using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace inventoryweb.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ImportController : ControllerBase
    {
        private readonly string? _connStr;

        public ImportController(IConfiguration configuration)
        {
            _connStr = configuration.GetConnectionString("DefaultConnection");
        }

        // ── UPLOAD CSV ────────────────────────────────────────────────────────
        [HttpPost("upload")]
        public async Task<IActionResult> UploadCsv(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file uploaded." });

            using var reader     = new StreamReader(file.OpenReadStream());
            using var connection = new MySqlConnection(_connStr);
            await connection.OpenAsync();
            await reader.ReadLineAsync(); // skip header

            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var v = line.Split(',');
                if (v.Length < 7) continue;

                using var cmd = new MySqlCommand(@"
                    INSERT INTO `import` (tag, type, serial_no, status, building, room, `from`)
                    VALUES (@tag, @type, @serial_no, @status, @building, @room, @from)",
                    connection);

                cmd.Parameters.AddWithValue("@tag",       v[0].Trim().Replace("\"", ""));
                cmd.Parameters.AddWithValue("@type",      v[1].Trim().Replace("\"", ""));
                cmd.Parameters.AddWithValue("@serial_no", v[2].Trim().Replace("\"", ""));
                cmd.Parameters.AddWithValue("@status",    v[3].Trim().Replace("\"", ""));
                cmd.Parameters.AddWithValue("@building",  v[4].Trim().Replace("\"", ""));
                cmd.Parameters.AddWithValue("@room",      v[5].Trim().Replace("\"", ""));
                cmd.Parameters.AddWithValue("@from",      v[6].Trim().Replace("\"", ""));
                await cmd.ExecuteNonQueryAsync();
            }

            return Ok(new { message = "CSV imported successfully." });
        }

        // ── GET ALL IMPORT ROWS ───────────────────────────────────────────────
        [HttpGet("rows")]
        public async Task<IActionResult> GetRows()
        {
            using var connection = new MySqlConnection(_connStr);
            await connection.OpenAsync();

            var rows = new List<object>();
            using var cmd = new MySqlCommand(
                "SELECT id, tag, type, serial_no, status, building, room, `from` FROM `import` ORDER BY id DESC",
                connection);
            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                rows.Add(new {
                    id        = rdr["id"],
                    tag       = rdr["tag"],
                    type      = rdr["type"],
                    serial_no = rdr["serial_no"],
                    status    = rdr["status"],
                    building  = rdr["building"],
                    room      = rdr["room"],
                    from      = rdr["from"]
                });
            }
            return Ok(rows);
        }

        // ── CLEAR IMPORT TABLE ───────────────────────────────────────────────────────
        [HttpDelete("clear")]
        public async Task<IActionResult> ClearImport()
        {
            using var connection = new MySqlConnection(_connStr);
            await connection.OpenAsync();

            using var cmd = new MySqlCommand("TRUNCATE TABLE `import`", connection);
            await cmd.ExecuteNonQueryAsync();

            return Ok(new { message = "Import table cleared." });
        }

        // ── UPDATE A ROW IN IMPORT ────────────────────────────────────────────
        [HttpPut("rows/{id}")]
        public async Task<IActionResult> UpdateRow(int id, [FromBody] ImportRowDto row)
        {
            using var connection = new MySqlConnection(_connStr);
            await connection.OpenAsync();

            using var cmd = new MySqlCommand(@"
                UPDATE `import`
                SET tag=@tag, type=@type, serial_no=@serial_no,
                    status=@status, building=@building, room=@room, `from`=@from
                WHERE id=@id",
                connection);

            cmd.Parameters.AddWithValue("@id",        id);
            cmd.Parameters.AddWithValue("@tag",       row.Tag);
            cmd.Parameters.AddWithValue("@type",      row.Type);
            cmd.Parameters.AddWithValue("@serial_no", row.SerialNo);
            cmd.Parameters.AddWithValue("@status",    row.Status);
            cmd.Parameters.AddWithValue("@building",  row.Building);
            cmd.Parameters.AddWithValue("@room",      row.Room);
            cmd.Parameters.AddWithValue("@from",      row.From);

            var affected = await cmd.ExecuteNonQueryAsync();
            if (affected == 0) return NotFound(new { message = "Row not found." });

            return Ok(new { message = "Row updated." });
        }

        // ── DELETE A ROW FROM IMPORT ──────────────────────────────────────────
        [HttpDelete("rows/{id}")]
        public async Task<IActionResult> DeleteRow(int id)
        {
            using var connection = new MySqlConnection(_connStr);
            await connection.OpenAsync();

            using var cmd = new MySqlCommand("DELETE FROM `import` WHERE id=@id", connection);
            cmd.Parameters.AddWithValue("@id", id);
            var affected = await cmd.ExecuteNonQueryAsync();
            if (affected == 0) return NotFound(new { message = "Row not found." });

            return Ok(new { message = "Row deleted." });
        }

        // ── GET TARGET TABLES FROM type_peri ──────────────────────────────────
        [HttpGet("tables")]
        public async Task<IActionResult> GetTables()
        {
            using var connection = new MySqlConnection(_connStr);
            await connection.OpenAsync();

            var tables = new List<object>();
            using var cmd = new MySqlCommand(
                "SELECT type, display_name FROM type_peri ORDER BY display_name", connection);
            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
                tables.Add(new { type = rdr["type"], display_name = rdr["display_name"] });

            return Ok(tables);
        }

        // ── MOVE ROW → target table, resolve all FKs ──────────────────────────
        [HttpPost("move/{id}")]
        public async Task<IActionResult> MoveRow(int id, [FromBody] MoveRequestDto req)
        {
            if (string.IsNullOrWhiteSpace(req.TargetTable))
                return BadRequest(new { message = "Target table is required." });

            // Sanitize table name — letters, digits, underscores only
            var targetTable = System.Text.RegularExpressions.Regex
                .Replace(req.TargetTable.Trim(), @"[^\w]", "_");

            using var connection = new MySqlConnection(_connStr);
            await connection.OpenAsync();
            using var tx = await connection.BeginTransactionAsync();

            try
            {
                // 1. Fetch the import row
                ImportRowDto? row = null;
                using (var cmd = new MySqlCommand(
                    "SELECT tag, type, serial_no, status, building, room, `from` FROM `import` WHERE id=@id",
                    connection, (MySqlTransaction)tx))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using var rdr = await cmd.ExecuteReaderAsync();
                    if (await rdr.ReadAsync())
                    {
                        row = new ImportRowDto
                        {
                            Tag      = rdr["tag"].ToString()       ?? "",
                            Type     = rdr["type"].ToString()      ?? "",
                            SerialNo = rdr["serial_no"].ToString() ?? "",
                            Status   = rdr["status"].ToString()    ?? "",
                            Building = rdr["building"].ToString()  ?? "",
                            Room     = rdr["room"].ToString()      ?? "",
                            From     = rdr["from"].ToString()      ?? ""
                        };
                    }
                }
                if (row == null) return NotFound(new { message = "Import row not found." });

                // 2. Ensure target table exists — clone template if not
                bool tableExists;
                using (var cmd = new MySqlCommand(@"
                    SELECT COUNT(*) FROM information_schema.tables
                    WHERE table_schema = DATABASE() AND table_name = @t",
                    connection, (MySqlTransaction)tx))
                {
                    cmd.Parameters.AddWithValue("@t", targetTable);
                    tableExists = Convert.ToInt64(await cmd.ExecuteScalarAsync()) > 0;
                }

                if (!tableExists)
                {
                    // Clone structure from template_new_assets
                    using var create = new MySqlCommand(
                        $"CREATE TABLE `{EscapeId(targetTable)}` LIKE template_new_assets",
                        connection, (MySqlTransaction)tx);
                    await create.ExecuteNonQueryAsync();

                    // Register in type_peri
                    using var reg = new MySqlCommand(
                        "INSERT INTO type_peri (type, display_name) VALUES (@t, @dn)",
                        connection, (MySqlTransaction)tx);
                    reg.Parameters.AddWithValue("@t",  targetTable);
                    reg.Parameters.AddWithValue("@dn", targetTable);
                    await reg.ExecuteNonQueryAsync();
                }

                // 3. Resolve status_id (auto-create if missing)
                int? statusId = null;
                if (!string.IsNullOrWhiteSpace(row.Status))
                {
                    statusId = await ResolveOrCreate(
                        connection, (MySqlTransaction)tx,
                        lookupSql: "SELECT id FROM status WHERE LOWER(status) = LOWER(@v) LIMIT 1",
                        insertSql: "INSERT INTO status (status) VALUES (@v); SELECT LAST_INSERT_ID();",
                        value:     row.Status.Trim());
                }

                // 4. Resolve from_id (auto-create if missing)
                int? fromId = null;
                if (!string.IsNullOrWhiteSpace(row.From))
                {
                    fromId = await ResolveOrCreate(
                        connection, (MySqlTransaction)tx,
                        lookupSql: "SELECT id FROM `from` WHERE LOWER(source) = LOWER(@v) LIMIT 1",
                        insertSql: "INSERT INTO `from` (source) VALUES (@v); SELECT LAST_INSERT_ID();",
                        value:     row.From.Trim());
                }

                // 5. Resolve building_id → room_id → loc_id (auto-create each if missing)
                int? locId = null;
                if (!string.IsNullOrWhiteSpace(row.Building) && !string.IsNullOrWhiteSpace(row.Room))
                {
                    int buildingId = await ResolveOrCreate(
                        connection, (MySqlTransaction)tx,
                        lookupSql: "SELECT id FROM building WHERE LOWER(name) = LOWER(@v) LIMIT 1",
                        insertSql: "INSERT INTO building (name) VALUES (@v); SELECT LAST_INSERT_ID();",
                        value:     row.Building.Trim());

                    int roomId = await ResolveOrCreate(
                        connection, (MySqlTransaction)tx,
                        lookupSql: "SELECT id FROM room WHERE LOWER(name) = LOWER(@v) LIMIT 1",
                        insertSql: "INSERT INTO room (name) VALUES (@v); SELECT LAST_INSERT_ID();",
                        value:     row.Room.Trim());

                    locId = await ResolveOrCreateLoc(
                        connection, (MySqlTransaction)tx, buildingId, roomId);
                }

                // 6. Insert into target table
                using (var cmd = new MySqlCommand($@"
                    INSERT INTO `{EscapeId(targetTable)}`
                        (tag, serialno, status_id, locid, `from`)
                    VALUES
                        (@tag, @serialno, @statusId, @locId, @fromId)",
                    connection, (MySqlTransaction)tx))
                {
                    cmd.Parameters.AddWithValue("@tag",      row.Tag);
                    cmd.Parameters.AddWithValue("@serialno", row.SerialNo);
                    cmd.Parameters.AddWithValue("@statusId", statusId.HasValue ? (object)statusId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@locId",    locId.HasValue    ? (object)locId.Value    : DBNull.Value);
                    cmd.Parameters.AddWithValue("@fromId",   fromId.HasValue   ? (object)fromId.Value   : DBNull.Value);
                    await cmd.ExecuteNonQueryAsync();
                }

                // 7. Delete from import
                using (var cmd = new MySqlCommand(
                    "DELETE FROM `import` WHERE id=@id", connection, (MySqlTransaction)tx))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    await cmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
                return Ok(new { message = $"Row moved to '{targetTable}' successfully." });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, new { message = "Move failed.", detail = ex.Message });
            }
        }

        // ── HELPERS ───────────────────────────────────────────────────────────

        private static string EscapeId(string name) => name.Replace("`", "``");

        /// <summary>Looks up a value; if not found, inserts it and returns the new id.</summary>
        private static async Task<int> ResolveOrCreate(
            MySqlConnection conn,
            MySqlTransaction tx,
            string lookupSql,
            string insertSql,
            string value)
        {
            using (var cmd = new MySqlCommand(lookupSql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@v", value);
                var existing = await cmd.ExecuteScalarAsync();
                if (existing != null) return Convert.ToInt32(existing);
            }
            using (var cmd = new MySqlCommand(insertSql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@v", value);
                return Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
        }

        /// <summary>Looks up a loc row by buildingid+roomid; creates it if not found.</summary>
        private static async Task<int> ResolveOrCreateLoc(
            MySqlConnection conn,
            MySqlTransaction tx,
            int buildingId,
            int roomId)
        {
            using (var cmd = new MySqlCommand(
                "SELECT id FROM loc WHERE buildingid=@bid AND roomid=@rid LIMIT 1",
                conn, tx))
            {
                cmd.Parameters.AddWithValue("@bid", buildingId);
                cmd.Parameters.AddWithValue("@rid", roomId);
                var existing = await cmd.ExecuteScalarAsync();
                if (existing != null) return Convert.ToInt32(existing);
            }
            using (var cmd = new MySqlCommand(
                "INSERT INTO loc (buildingid, roomid) VALUES (@bid, @rid); SELECT LAST_INSERT_ID();",
                conn, tx))
            {
                cmd.Parameters.AddWithValue("@bid", buildingId);
                cmd.Parameters.AddWithValue("@rid", roomId);
                return Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }
        }
    }

    // ── DTOs ──────────────────────────────────────────────────────────────────
    public class ImportRowDto
    {
        public string Tag      { get; set; } = "";
        public string Type     { get; set; } = "";
        public string SerialNo { get; set; } = "";
        public string Status   { get; set; } = "";
        public string Building { get; set; } = "";
        public string Room     { get; set; } = "";
        public string From     { get; set; } = "";
    }

    public class MoveRequestDto
    {
        public string TargetTable { get; set; } = "";
    }
}
