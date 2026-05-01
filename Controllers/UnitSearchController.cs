using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/unitsearch")]
public class UnitSearchController : ControllerBase
{
    private readonly string? _connStr;

    public UnitSearchController(IConfiguration configuration)
    {
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }

    [HttpGet("available/{column}")]
    public async Task<IActionResult> Search(string column, [FromQuery] string q = "")
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "monitor", "keyboard", "mouse", "lan", "avr",
            "hdmi", "powercord", "building", "room", "from"  // added from
        };

        if (!allowed.Contains(column))
            return BadRequest("Invalid column.");

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        string sql;
        var cmd = new MySqlCommand();
        cmd.Connection = conn;

        var safeCol = column.ToLower();

        if (safeCol == "building")
        {
            sql = @"SELECT id, name AS tag FROM building
                    WHERE (@q = '' OR name LIKE @qlike)
                    ORDER BY name LIMIT 20";
        }
        else if (safeCol == "room")
        {
            sql = @"SELECT id, name AS tag FROM room
                    WHERE (@q = '' OR name LIKE @qlike)
                    ORDER BY name LIMIT 20";
        }
        else if (safeCol == "from")
        {
            // backticks required — from is a reserved word in MySQL
            sql = @"SELECT id, source AS tag FROM `from`
                    WHERE (@q = '' OR source LIKE @qlike)
                    ORDER BY source LIMIT 20";
        }
        else
        {
            // peripheral tables: filter by inactive status
            sql = $@"SELECT p.id, p.tag FROM `{safeCol}` p
                     JOIN status s ON p.status_id = s.id
                     WHERE LOWER(s.status) = 'inactive'
                     AND (@q = '' OR p.tag LIKE @qlike)
                     ORDER BY p.tag LIMIT 20";
        }

        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@q", q);
        cmd.Parameters.AddWithValue("@qlike", $"%{q}%");

        var results = new List<object>();
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new
            {
                id  = Convert.ToInt32(reader["id"]),
                tag = reader["tag"]?.ToString()
            });
        }

        return Ok(results);
    }
}