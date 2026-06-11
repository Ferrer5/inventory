using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Microsoft.Extensions.Configuration;
using inventoryweb.Models;

namespace inventoryweb.Controllers
{
    [ApiController]
    [Route("api/borrow")]
    public class BorrowController : ControllerBase
    {
        private readonly string? _connStr;

        public BorrowController(IConfiguration configuration)
        {
            _connStr = configuration.GetConnectionString("DefaultConnection");
        }

        private async Task SyncBorrowList(MySqlConnection connection)
        {
            var typeNames = new List<(string type, string displayName)>();
            var typesQuery = new MySqlCommand(
                "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE type IS NOT NULL", connection);
            using var reader = await typesQuery.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                typeNames.Add((reader.GetString(0), reader.GetString(1)));
            reader.Close();
        
            if (typeNames.Count == 0) return;
        
            // ── Get all column names from units table ─────────────────────────────
            var unitColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var colCmd = new MySqlCommand(@"
                SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'units'", connection))
            using (var colReader = await colCmd.ExecuteReaderAsync())
            {
                while (await colReader.ReadAsync())
                    unitColumns.Add(colReader.GetString(0));
            }

            var periCoreTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "powercordcpu",
                "avrs",
                "hdmi",
                "powercord",
                "sysunit",
                "lan"
            };
            // ── Filter out types that are directly linked to units as FK columns ──
            // e.g. monitor_id, keyboard_id, mouse_id — these are part of a unit, not standalone
            var filteredTypes = typeNames.Where(t => !periCoreTypes.Contains(t.type)).ToList();
        
            // ── Build union parts for filtered peripheral types ───────────────────
            var unionParts = filteredTypes.Select(t =>
                $"SELECT '{t.type}' AS type, '{t.displayName}' AS display_name, COUNT(*) AS cnt " +
                $"FROM `{t.type}` JOIN status ON `{t.type}`.status_id = status.id " +
                $"WHERE status.id = 2"  // inactive status id = 2
            ).ToList();
        
            // ── Add units as PC-Set — count inactive units (status_id = 2) ────────
            unionParts.Add(
                "SELECT 'units' AS type, 'PC-Set' AS display_name, COUNT(*) AS cnt " +
                "FROM units WHERE units.status_id = 2"
            );
        
            var sql = $@"
                INSERT INTO borrowlist (name, display_name, quantity)
                SELECT type, display_name, cnt FROM (
                    {string.Join(" UNION ALL ", unionParts)}
                ) AS counts
                ON DUPLICATE KEY UPDATE 
                    quantity = VALUES(quantity),
                    display_name = VALUES(display_name)";
        
            await new MySqlCommand(sql, connection).ExecuteNonQueryAsync();
        
            await new MySqlCommand(@"
                UPDATE borrowlist 
                SET availability = CASE WHEN quantity > 0 THEN 1 ELSE 0 END",
                connection).ExecuteNonQueryAsync();
        }

        [HttpGet("available")]
        public async Task<IActionResult> GetAvailableItems()
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();
                await SyncBorrowList(connection); 

                var query = new MySqlCommand("SELECT id, display_name, quantity, pic FROM borrowlist WHERE quantity > 0 AND availability = 1 ", connection);

                var items = new List<object>();
                using var reader = await query.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    string? picBase64 = null;

                    if (!reader.IsDBNull(reader.GetOrdinal("pic")))
                    {
                        byte[] picBytes = (byte[])reader["pic"];
                        picBase64 = Convert.ToBase64String(picBytes);
                    }

                    items.Add(new
                    {
                        id = reader["id"],
                        name = reader["display_name"],
                        quantity = reader["quantity"],
                        pic = picBase64
                    });
                }

                return Ok(items);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error: " + ex.Message });
            }
        }

          [HttpGet("borrowed/{studentId}")]
public async Task<IActionResult> GetBorrowed(int studentId)
{
    try
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();
        await SyncBorrowList(connection); 

        var query = new MySqlCommand(@"
            SELECT b.id, bl.display_name, b.quantity, b.datecreated, b.duedate, bs.sts as status, bl.pic 
            FROM borrow b 
            LEFT JOIN borrowlist bl ON b.item_id = bl.id 
            LEFT JOIN bstatus bs ON b.borrowstatus = bs.id 
            WHERE b.studentid = @sid AND b.borrowstatus IN (1, 5)
            ORDER BY b.datecreated DESC", connection);
        query.Parameters.AddWithValue("@sid", studentId);

        var items = new List<object>();
        using var reader = await query.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            string? picBase64 = null;
            if (!reader.IsDBNull(reader.GetOrdinal("pic")))
            {
                byte[] picBytes = (byte[])reader["pic"];
                picBase64 = Convert.ToBase64String(picBytes);
            }
            items.Add(new
            {
                id = reader["id"],
                name = reader["display_name"],
                quantity = reader["quantity"],
                date = reader["datecreated"],
                status = reader["status"],
                deadline = reader["duedate"],
                pic = picBase64
            });
        }
        return Ok(items);
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { message = "Error: " + ex.Message });
    }
}

       [HttpGet("reserved/{studentId}")]
        public async Task<IActionResult> GetReserved(int studentId)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var query = new MySqlCommand(@"
                    SELECT b.id, bl.display_name, b.quantity, b.datecreated, b.duedate, 
                           r.id as record_id, bs.sts as status, bl.pic 
                    FROM borrow b 
                    LEFT JOIN borrowlist bl ON b.item_id = bl.id 
                    LEFT JOIN bstatus bs ON b.borrowstatus = bs.id 
                    LEFT JOIN record r ON r.borrowid = b.id
                    WHERE b.studentid = @sid AND (b.borrowstatus = 3 OR b.borrowstatus = 6)
                    ORDER BY b.datecreated DESC", connection);
                query.Parameters.AddWithValue("@sid", studentId);

                var items = new List<object>();
                using var reader = await query.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    string? picBase64 = null;
                    if (!reader.IsDBNull(reader.GetOrdinal("pic")))
                    {
                        byte[] picBytes = (byte[])reader["pic"];
                        picBase64 = Convert.ToBase64String(picBytes);
                    }
                    items.Add(new
                    {
                        id = reader["id"],
                        name = reader["display_name"],
                        quantity = reader["quantity"],
                        date = reader["datecreated"],
                        status = reader["status"],
                        deadline = reader["duedate"],
                        record_id = reader["record_id"] == DBNull.Value ? null : (object)reader["record_id"],
                        pic = picBase64
                    });
                }
                return Ok(items);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error: " + ex.Message });
            }
        }
         [HttpGet("returned/{studentId}")]
public async Task<IActionResult> GetReturned(int studentId)
{
    try
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        // Join record to get actual return date
        var query = new MySqlCommand(@"
            SELECT b.id, bl.display_name, b.quantity, b.datecreated, b.duedate, 
                   bs.sts as status, bl.pic, r.datereturned
            FROM borrow b 
            LEFT JOIN borrowlist bl ON b.item_id = bl.id 
            LEFT JOIN bstatus bs ON b.borrowstatus = bs.id 
            LEFT JOIN record r ON r.borrowid = b.id
            WHERE b.studentid = @sid AND b.borrowstatus = 2
            ORDER BY b.datecreated DESC", connection);
        query.Parameters.AddWithValue("@sid", studentId);

        var items = new List<object>();
        using var reader = await query.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            string? picBase64 = null;
            if (!reader.IsDBNull(reader.GetOrdinal("pic")))
            {
                byte[] picBytes = (byte[])reader["pic"];
                picBase64 = Convert.ToBase64String(picBytes);
            }

            string? dateReturned = null;
            if (!reader.IsDBNull(reader.GetOrdinal("datereturned")))
                dateReturned = reader["datereturned"].ToString();

            items.Add(new
            {
                id = reader["id"],
                name = reader["display_name"],
                quantity = reader["quantity"],
                date = reader["datecreated"],
                status = reader["status"],
                deadline = reader["duedate"],
                datereturned = dateReturned,
                pic = picBase64
            });
        }
        return Ok(items);
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { message = "Error: " + ex.Message });
    }
}

        [HttpPost("borrow")]
        public async Task<IActionResult> CreateBorrow([FromBody] BorrowRequest request)
        {
            if (request == null)
                return BadRequest(new { message = "Invalid Request" });

            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var checkQty = new MySqlCommand("SELECT quantity FROM borrowlist WHERE id = @id", connection);
                checkQty.Parameters.AddWithValue("@id", request.ItemId);
                var available = Convert.ToInt32(await checkQty.ExecuteScalarAsync());

                if (request.Quantity > available)
                    return BadRequest(new { message = $"Only {available} available" });

                var nameCmd = new MySqlCommand("SELECT name FROM borrowlist WHERE id = @id", connection);
                nameCmd.Parameters.AddWithValue("@id", request.ItemId);
                var itemName = await nameCmd.ExecuteScalarAsync() as string;

                var studentCmd = new MySqlCommand(
                    "SELECT CONCAT(studentfname, ' ', studentlname) FROM studentinfo WHERE studentid = @sid", connection);
                studentCmd.Parameters.AddWithValue("@sid", request.StudentId);
                var studentName = await studentCmd.ExecuteScalarAsync() as string;

                var borrow = new MySqlCommand(@"INSERT INTO borrow (studentid, item_id, quantity, datecreated, duedate, borrowstatus) VALUES (@studentid, @itemid, @quantity, NOW(), @duedate, @status)", connection);

                borrow.Parameters.AddWithValue("@studentid", request.StudentId);
                borrow.Parameters.AddWithValue("@itemid", request.ItemId);
                borrow.Parameters.AddWithValue("@quantity", request.Quantity);
                borrow.Parameters.AddWithValue("@duedate",
                    string.IsNullOrEmpty(request.Deadline) ? DBNull.Value : request.Deadline);
                borrow.Parameters.AddWithValue("@status", 3);
                await borrow.ExecuteNonQueryAsync();

                var update = new MySqlCommand("UPDATE borrowlist SET quantity = quantity - @quantity WHERE id = @id", connection);
                update.Parameters.AddWithValue("@quantity", request.Quantity);
                update.Parameters.AddWithValue("@id", request.ItemId);
                await update.ExecuteNonQueryAsync();

                var notifMsg = $"{studentName} requested to borrow {request.Quantity}x {itemName}.";
                var notifCmd = new MySqlCommand("INSERT INTO notifications (notif, `read`, studentid) VALUES (@msg, 0, -1)", connection);
                notifCmd.Parameters.AddWithValue("@msg", notifMsg);
                await notifCmd.ExecuteNonQueryAsync();

                return Ok(new { message = "Borrow request submitted! Please wait." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error: " + ex.Message });
            }
        }

    
       [HttpPost("return/{borrowId}")]
        public async Task<IActionResult> ReturnItem(int borrowId, [FromBody] ReturnRequest request)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var getCmd = new MySqlCommand(
                    "SELECT item_id, quantity FROM borrow WHERE id = @id", connection);
                getCmd.Parameters.AddWithValue("@id", borrowId);

                int itemId = 0, quantity = 0;
                using var reader = await getCmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    itemId   = Convert.ToInt32(reader["item_id"]);
                    quantity = Convert.ToInt32(reader["quantity"]);
                }
                reader.Close();

                if (itemId == 0)
                    return NotFound(new { message = "Borrow record not found" });

                // If defect — look up type from type_peri via borrowlist.name
                if (request.ReturnReasonId == 3 && !string.IsNullOrEmpty(request.DefectDescription))
                {
                    var typeCmd = new MySqlCommand(@"
                        SELECT tp.display_name 
                        FROM borrowlist bl
                        LEFT JOIN type_peri tp ON bl.name = tp.type
                        WHERE bl.id = @itemid", connection);
                    typeCmd.Parameters.AddWithValue("@itemid", itemId);
                    var itemType = await typeCmd.ExecuteScalarAsync() as string ?? "Unknown";

                    var defectCmd = new MySqlCommand(@"
                        INSERT INTO defective_info (date, text, type, itemid)
                        VALUES (NOW(), @text, @type, @itemid)", connection);
                    defectCmd.Parameters.AddWithValue("@text", request.DefectDescription);
                    defectCmd.Parameters.AddWithValue("@type", itemType);
                    defectCmd.Parameters.AddWithValue("@itemid", itemId);
                    await defectCmd.ExecuteNonQueryAsync();
                }

                // Map reason to bstatus
                int borrowStatus = request.ReturnReasonId switch
                {
                    6 => 7,  // Lost
                    3 => 9,  // Damaged
                    _ => 4   // returnpending (Done Using)
                };

                var updateCmd = new MySqlCommand(
                    "UPDATE borrow SET borrowstatus = @bstatus WHERE id = @id", connection);
                updateCmd.Parameters.AddWithValue("@id", borrowId);
                updateCmd.Parameters.AddWithValue("@bstatus", borrowStatus);
                await updateCmd.ExecuteNonQueryAsync();

                return Ok(new { message = "Returned successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error: " + ex.Message });
            }
        }

       

        [HttpGet("item/{id}")]
        public async Task<IActionResult> GetItem([FromRoute] int id)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();
                await SyncBorrowList(connection); 

                var query = new MySqlCommand("SELECT id, display_name, quantity, pic FROM borrowlist WHERE id = @id", connection);
                query.Parameters.AddWithValue("@id", id);

                using var reader = await query.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    string? picBase64 = null;
                    if (!reader.IsDBNull(reader.GetOrdinal("pic")))
                    {
                        byte[] picBytes = (byte[])reader["pic"];
                        picBase64 = Convert.ToBase64String(picBytes);
                    }

                    var itemId = reader["id"];
                    var name = reader["display_name"];
                    var quantity = reader["quantity"];
                    reader.Close();

                    var reservedCmd = new MySqlCommand("SELECT COALESCE(SUM(quantity), 0) FROM borrow WHERE item_id = @id AND borrowstatus = 3", connection);
                    reservedCmd.Parameters.AddWithValue("@id", itemId);
                    var reserved = await reservedCmd.ExecuteScalarAsync();

                    return Ok(new { id = itemId, name, quantity, reserved, pic = picBase64 });
                }

                return NotFound(new { message = "Item not found." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error: " + ex.Message });
            }
        }
    }
}
