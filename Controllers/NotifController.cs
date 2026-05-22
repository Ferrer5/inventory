using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Microsoft.Extensions.Configuration;


namespace inventoryweb.Controllers
{
    [ApiController]
    [Route("api/notif")]
    public class NotifController : ControllerBase
    {
        private readonly string? _connStr;

        public NotifController(IConfiguration config)
        {
            _connStr = config.GetConnectionString("DefaultConnection");
        }

        [HttpGet("{studentId}")]
        public async Task<IActionResult> GetNotifications(int studentId)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();
                var query = new MySqlCommand(@"SELECT id, notif, `read` FROM notifications WHERE studentid = @sid ORDER BY id DESC", connection);
                query.Parameters.AddWithValue("@sid", studentId);
                var items = new List<object>();
                using var reader = await query.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    items.Add(new
                    {
                        id = reader["id"],
                        message = reader["notif"],
                        read = reader["read"] != DBNull.Value && Convert.ToInt32(reader["read"]) == 1
                    });
                }
                return Ok(items);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error: " + ex.Message
                });
            }
        }

        [HttpGet("unread/{studentId}")]
        public async Task<IActionResult> GetUnreadCount(int studentId)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var query = new MySqlCommand(@"SELECT COUNT(*) FROM notifications WHERE studentid = @sid AND `read` = 0 OR `read` IS NULL" , connection);
                query.Parameters.AddWithValue("@sid", studentId);
                var count = Convert.ToInt32(await query.ExecuteScalarAsync());
                return Ok(new
                {
                    unread = count
                });

            } catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error: " + ex.Message
                });
            }
        }

        [HttpPost("markread/{studentId}")]
        public async Task<IActionResult> MarkAllRead(int studentId)
        {
            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();
                var query = new MySqlCommand(@"UPDATE notifications SET `read` = 1 WHERE studentid = @sid", connection);
                query.Parameters.AddWithValue("@sid", studentId);
                await query.ExecuteNonQueryAsync();

                return Ok(new
                {
                    message = "Marked as read."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error: " + ex.Message
                });
            }
        }
    }
}