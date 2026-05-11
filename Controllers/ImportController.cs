using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace inventoryweb.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ImportController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public ImportController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadCsv(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new
                {
                    message = "No file uploaded."
                });
            }

            var connectionString =
                _configuration.GetConnectionString("DefaultConnection");

            using var reader =
                new StreamReader(file.OpenReadStream());

            // SKIP HEADER
            await reader.ReadLineAsync();

            using var connection =
                new MySqlConnection(connectionString);

            await connection.OpenAsync();
            
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var values = line.Split(',');

                if (values.Length < 7)
                    continue;

                string query = @"
                    INSERT INTO import
                    (
                        tag,
                        type,
                        serial_no,
                        status,
                        building,
                        room,
                        `from`
                    )
                    VALUES
                    (
                        @tag,
                        @type,
                        @serial_no,
                        @status,
                        @building,
                        @room,
                        @from
                    )";

                using var cmd =
                    new MySqlCommand(query, connection);

                 cmd.Parameters.AddWithValue("@tag", values[0].Trim().Replace("\"", ""));
cmd.Parameters.AddWithValue("@type", values[1].Trim().Replace("\"", ""));
cmd.Parameters.AddWithValue("@serial_no", values[2].Trim().Replace("\"", ""));
cmd.Parameters.AddWithValue("@status", values[3].Trim().Replace("\"", ""));
cmd.Parameters.AddWithValue("@building", values[4].Trim().Replace("\"", ""));
cmd.Parameters.AddWithValue("@room", values[5].Trim().Replace("\"", ""));
cmd.Parameters.AddWithValue("@from", values[6].Trim().Replace("\"", ""));

                await cmd.ExecuteNonQueryAsync();
            }

            return Ok(new
            {
                message = "CSV imported successfully."
            });
        }
    }
}
