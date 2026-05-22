using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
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
        // static non-peripheral columns
        var staticAllowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "building", "room", "from"
        };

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
        else if (safeCol == "sysunit")
        {
            sql = @"SELECT s.id, s.tag FROM sysunit s
                    JOIN status st ON s.status_id = st.id
                    WHERE LOWER(st.status) = 'inactive'
                    AND (@q = '' OR s.tag LIKE @qlike)
                    ORDER BY s.tag LIMIT 20";
        }
        else if (safeCol == "room")
        {
            sql = @"SELECT id, name AS tag FROM room
                    WHERE (@q = '' OR name LIKE @qlike)
                    ORDER BY name LIMIT 20";
        }
        else if (safeCol == "from")
        {
            sql = @"SELECT id, source AS tag FROM `from`
                    WHERE (@q = '' OR source LIKE @qlike)
                    ORDER BY source LIMIT 20";
        }
        else if (safeCol == "type")
        {
            sql = @"SELECT id, display_name AS tag FROM type_peri
                    WHERE (@q = '' OR type LIKE @qlike OR display_name LIKE @qlike)
                    ORDER BY display_name LIMIT 20";
        }
        else if (safeCol == "powercord")
        {
            sql = @"SELECT p.id, p.tag FROM powercord p
                    JOIN status s ON p.status_id = s.id
                    WHERE LOWER(s.status) = 'inactive'
                    AND (@q = '' OR p.tag LIKE @qlike)
                    ORDER BY p.tag LIMIT 20";
        }
        else if (safeCol == "powercordcpu")
        {
            sql = @"SELECT p.id, p.tag FROM powercordcpu p
                    JOIN status s ON p.status_id = s.id
                    WHERE LOWER(s.status) = 'inactive'
                    AND (@q = '' OR p.tag LIKE @qlike)
                    ORDER BY p.tag LIMIT 20";
        }
    
        else
        {
            // dynamically look up actual table name from type_peri
            var typeCmd = new MySqlCommand(
                @"SELECT type FROM type_peri 
                  WHERE LOWER(@col) LIKE CONCAT(LOWER(type), '%')
                  OR LOWER(type) LIKE CONCAT(LOWER(@col), '%')
                  LIMIT 1", conn);
            typeCmd.Parameters.AddWithValue("@col", safeCol);
            var tableName = await typeCmd.ExecuteScalarAsync() as string;

            if (string.IsNullOrEmpty(tableName))
                return BadRequest("Invalid column.");

            sql = $@"SELECT p.id, p.tag FROM `{tableName}` p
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