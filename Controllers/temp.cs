using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;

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
            var syncQuery = new MySqlCommand(@"
                UPDATE borrowlist bl
                JOIN (
                    SELECT 'monitor'    AS type, COUNT(*) AS cnt FROM monitor    JOIN status ON monitor.status    = status.id WHERE status.status = 'inactive'
                    UNION ALL
                    SELECT 'keyboard'   AS type, COUNT(*) AS cnt FROM keyboard   JOIN status ON keyboard.status   = status.id WHERE status.status = 'inactive'
                    UNION ALL
                    SELECT 'mouse'      AS type, COUNT(*) AS cnt FROM mouse      JOIN status ON mouse.status      = status.id WHERE status.status = 'inactive'
                    UNION ALL
                    SELECT 'avrs'       AS type, COUNT(*) AS cnt FROM avrs       JOIN status ON avrs.status       = status.id WHERE status.status = 'inactive'
                    UNION ALL
                    SELECT 'lan'        AS type, COUNT(*) AS cnt FROM lan        JOIN status ON lan.status        = status.id WHERE status.status = 'inactive'
                    UNION ALL
                    SELECT 'hdmi'       AS type, COUNT(*) AS cnt FROM hdmi       JOIN status ON hdmi.status       = status.id WHERE status.status = 'inactive'
                    UNION ALL
                    SELECT 'powercord'  AS type, COUNT(*) AS cnt FROM powercord  JOIN status ON powercord.status  = status.id WHERE status.status = 'inactive'
                ) AS counts ON bl.name = counts.type
                SET bl.quantity = counts.cnt", connection);

            await syncQuery.ExecuteNonQueryAsync();
        }

        [HttpGet("available")]
        public async Task<IActionResult> GetAvailableItems()
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var query = new MySqlCommand(
                    "SELECT id, name, quantity, pic FROM borrowlist WHERE quantity > 0 AND availability = 1", connection);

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
                        name = reader["name"],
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

                var query = new MySqlCommand(@"
                    SELECT b.id, bl.name, b.quantity, b.datecreated, b.deadline, b.tag, bs.sts as status, bl.pic 
                    FROM borrow b 
                    LEFT JOIN borrowlist bl ON b.item_id = bl.id 
                    LEFT JOIN bstatus bs ON b.borrowstatus = bs.id 
                    WHERE b.studentid = @sid AND b.borrowstatus = 1 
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
                        name = reader["name"],
                        quantity = reader["quantity"],
                        date = reader["datecreated"],
                        status = reader["status"],
                        deadline = reader["deadline"],
                        tag = reader["tag"],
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

        [HttpGet("item/{id}")]
        public async Task<IActionResult> GetItem([FromRoute] int id)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var query = new MySqlCommand("SELECT id, name, quantity, pic FROM borrowlist WHERE id = @id", connection);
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
                    var name = reader["name"];
                    var quantity = reader["quantity"];
                    reader.Close();

                    var reservedCmd = new MySqlCommand(
                        "SELECT COALESCE(SUM(quantity), 0) FROM borrow WHERE item_id = @id AND borrowstatus = 3", connection);
                    reservedCmd.Parameters.AddWithValue("@id", itemId);
                    var reserved = await reservedCmd.ExecuteScalarAsync();

                    return Ok(new
                    {
                        id = itemId,
                        name = name,
                        quantity = quantity,
                        reserved = reserved,
                        pic = picBase64
                    });
                }

                return NotFound(new { message = "Item not found." });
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

                var query = new MySqlCommand("SELECT quantity FROM borrowlist WHERE id = @id", connection);
                query.Parameters.AddWithValue("@id", request.ItemId);
                var available = Convert.ToInt32(await query.ExecuteScalarAsync());

                if (request.Quantity > available)
                    return BadRequest(new { message = $"Only {available} available" });

                var name = new MySqlCommand("SELECT name FROM borrowlist WHERE id = @id", connection);
                name.Parameters.AddWithValue("@id", request.ItemId);
                var item = await name.ExecuteScalarAsync() as string;

                var student = new MySqlCommand(
                    "SELECT CONCAT(studentfname, ' ', studentlname) FROM studentinfo WHERE studentid = @sid", connection);
                student.Parameters.AddWithValue("@sid", request.StudentId);
                var studentname = await student.ExecuteScalarAsync() as string;

                var borrow = new MySqlCommand(@"
                    INSERT INTO borrow (studentid, item_id, quantity, datecreated, deadline, borrowstatus, tag) 
                    VALUES (@studentid, @itemid, @quantity, NOW(), @deadline, @status, @tag)", connection);
                borrow.Parameters.AddWithValue("@studentid", request.StudentId);
                borrow.Parameters.AddWithValue("@itemid", request.ItemId);
                borrow.Parameters.AddWithValue("@quantity", request.Quantity);
                borrow.Parameters.AddWithValue("@deadline", request.Deadline);
                borrow.Parameters.AddWithValue("@status", string.IsNullOrEmpty(request.Tag) ? 5 : request.StatusId);
                borrow.Parameters.AddWithValue("@tag", string.IsNullOrEmpty(request.Tag) ? DBNull.Value : request.Tag);
                await borrow.ExecuteNonQueryAsync();

                await SyncBorrowList(connection);

                var notif = $"{studentname} requested to borrow {request.Quantity}x {item}. Please assign a tag.";
                var notifQuery = new MySqlCommand(@"
                    INSERT INTO notifications (notif, `read`, studentid) VALUES (@msg, 0, -1)", connection);
                notifQuery.Parameters.AddWithValue("@msg", notif);
                notifQuery.Parameters.AddWithValue("@sid", request.StudentId);
                await notifQuery.ExecuteNonQueryAsync();

                return Ok(new { message = "Borrow Request submitted! Please Wait" });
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
                    SELECT b.id, bl.name, b.quantity, b.datecreated, b.deadline, bs.sts as status, bl.pic 
                    FROM borrow b 
                    LEFT JOIN borrowlist bl ON b.item_id = bl.id 
                    LEFT JOIN bstatus bs ON b.borrowstatus = bs.id 
                    WHERE b.studentid = @sid AND b.borrowstatus = 3 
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
                        name = reader["name"],
                        quantity = reader["quantity"],
                        date = reader["datecreated"],
                        status = reader["status"],
                        deadline = reader["deadline"],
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

        [HttpPost("return/{borrowId}")]
        public async Task<IActionResult> ReturnItem(int borrowId)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var query = new MySqlCommand("SELECT item_id, quantity FROM borrow WHERE id = @id", connection);
                query.Parameters.AddWithValue("@id", borrowId);

                int itemId = 0, quantity = 0;
                using var reader = await query.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    itemId = Convert.ToInt32(reader["item_id"]);
                    quantity = Convert.ToInt32(reader["quantity"]);
                }
                reader.Close();

                if (itemId == 0)
                    return NotFound(new { message = "Borrow record not found" });

                var updateBorrow = new MySqlCommand("UPDATE borrow SET borrowstatus = 2 WHERE id = @id", connection);
                updateBorrow.Parameters.AddWithValue("@id", borrowId);
                await updateBorrow.ExecuteNonQueryAsync();

                await SyncBorrowList(connection);

                return Ok(new { message = "Returned Successfully!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error: " + ex.Message });
            }
        }
    }


    public class BorrowRequest
    {
        public int StudentId { get; set; }
        public int ItemId { get; set; }
        public int Quantity { get; set; }
        public string? Deadline { get; set; }
        public string? Tag { get; set; }
        public int StatusId { get; set; }
    }
}