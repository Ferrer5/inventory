using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;
using INVENTORYAPP.API.Models;

namespace INVENTORYAPP.API.Controllers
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

        [HttpGet("available")]
        public async Task<IActionResult> GetAvailableItems()
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var query = new MySqlCommand("SELECT id, name, quantity, pic FROM borrowlist WHERE quantity > 0 AND availability = 1 ", connection);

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

                var query = new MySqlCommand(@"SELECT b.id, bl.name, b.quantity, b.datecreated, b.duedate, b.tag as tag, bs.sts as status, bl.pic FROM borrow b LEFT JOIN borrowlist bl ON b.item_id = bl.id LEFT JOIN bstatus bs ON b.borrowstatus = bs.id WHERE b.studentid = @sid AND b.borrowstatus = 1 ORDER BY b.datecreated DESC", connection);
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
                        deadline = reader["duedate"],
                        tag = reader["tag"]?.ToString(),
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

                var query = new MySqlCommand(@"SELECT b.id, bl.name, b.quantity, b.datecreated, b.duedate, b.tag, bs.sts as status, bl.pic FROM borrow b LEFT JOIN borrowlist bl ON b.item_id = bl.id LEFT JOIN bstatus bs ON b.borrowstatus = bs.id WHERE b.studentid = @sid AND b.borrowstatus = 3 ORDER BY b.datecreated DESC", connection);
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
                        deadline = reader["duedate"],
                        tag = reader["tag"]?.ToString(),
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
                borrow.Parameters.AddWithValue("@status", 5);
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
        public async Task<IActionResult> ReturnItem(int borrowId)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var getCmd = new MySqlCommand("SELECT item_id, quantity FROM borrow WHERE id = @id", connection);
                getCmd.Parameters.AddWithValue("@id", borrowId);

                int itemId = 0, quantity = 0;
                using var reader = await getCmd.ExecuteReaderAsync();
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

                var restoreQty = new MySqlCommand("UPDATE borrowlist SET quantity = quantity + @quantity WHERE id = @id", connection);
                restoreQty.Parameters.AddWithValue("@quantity", quantity);
                restoreQty.Parameters.AddWithValue("@id", itemId);
                await restoreQty.ExecuteNonQueryAsync();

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

        [HttpGet("returned/{studentId}")]
        public async Task<IActionResult> GetReturned(int studentId)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var query = new MySqlCommand(@"SELECT b.id, bl.name, b.quantity, b.datecreated, b.duedate, b.tag, bs.sts as status, bl.pic FROM borrow b LEFT JOIN borrowlist bl ON b.item_id = bl.id LEFT JOIN bstatus bs ON b.borrowstatus = bs.id WHERE b.studentid = @sid AND b.borrowstatus = 2 ORDER BY b.datecreated DESC", connection);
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
                        deadline = reader["duedate"],
                        tag = reader["tag"]?.ToString(),
                        pic = picBase64
                    });
                }
                return Ok(items);
            } catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message= "Error " + ex.Message
                });
            }
        }
    }
}