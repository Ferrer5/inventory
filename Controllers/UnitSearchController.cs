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

    // ── GET /api/unitsearch/available/{column} ────────────────────────────────
    // Returns available (inactive) items for a given category type,
    // or lookup results for static columns (building, room, from).
    //
    // Static columns: building, room, from
    // Dynamic columns: any type in type_peri (monitor, keyboard, avrs, sysunit, etc.)
    //   — table name is resolved directly from type_peri.type
    //   — all use the same pattern: join status, filter inactive
    [HttpGet("available/{column}")]
    public async Task<IActionResult> Search(string column, [FromQuery] string q = "")
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        var safeCol = column.ToLower().Trim();

        string sql;
        MySqlCommand cmd;

        // ── Static non-item columns ───────────────────────────────────────────
        if (safeCol == "building")
        {
            sql = @"SELECT id, name AS tag FROM building
                    WHERE (@q = '' OR name LIKE @qlike)
                    ORDER BY name LIMIT 20";
            cmd = new MySqlCommand(sql, conn);
        }
        else if (safeCol == "room")
        {
            sql = @"SELECT id, name AS tag FROM room
                    WHERE (@q = '' OR name LIKE @qlike)
                    ORDER BY name LIMIT 20";
            cmd = new MySqlCommand(sql, conn);
        }
        else if (safeCol == "from")
        {
            sql = @"SELECT id, source AS tag FROM `from`
                    WHERE (@q = '' OR source LIKE @qlike)
                    ORDER BY source LIMIT 20";
            cmd = new MySqlCommand(sql, conn);
        }
        // ── type lookup (for Add Item form type field) ────────────────────────
        else if (safeCol == "type")
        {
            sql = @"SELECT id, display_name AS tag FROM type_peri
                    WHERE (@q = '' OR type LIKE @qlike OR display_name LIKE @qlike)
                    ORDER BY display_name LIMIT 20";
            cmd = new MySqlCommand(sql, conn);
        }
        else
        {
            // ── Dynamic item column — resolve table name from type_peri ───────
            // Exact match on type first, then fallback to prefix/suffix match
            // to handle column names like "avrs" → type "avrs", etc.
            var resolveCmd = new MySqlCommand(@"
                SELECT type FROM type_peri
                WHERE LOWER(type) = LOWER(@exact)
                   OR LOWER(@exact) LIKE CONCAT(LOWER(type), '%')
                   OR LOWER(type) LIKE CONCAT(LOWER(@exact), '%')
                ORDER BY
                    CASE WHEN LOWER(type) = LOWER(@exact) THEN 0 ELSE 1 END
                LIMIT 1", conn);
            resolveCmd.Parameters.AddWithValue("@exact", safeCol);

            var tableName = await resolveCmd.ExecuteScalarAsync() as string;

            if (string.IsNullOrEmpty(tableName))
                return BadRequest($"Unknown column: {column}");

            // All item tables share the same schema: id, tag, status_id → status
            // Only return inactive items (status_id = 2 / status = 'inactive')
            // so they can be assigned to a unit
            sql = $@"SELECT p.id, p.tag
                     FROM `{tableName.Replace("`", "``")}` p
                     JOIN status s ON p.status_id = s.id
                     WHERE LOWER(s.status) = 'inactive'
                     AND (@q = '' OR p.tag LIKE @qlike)
                     ORDER BY p.tag LIMIT 20";
            cmd = new MySqlCommand(sql, conn);
        }

        cmd.Parameters.AddWithValue("@q",     q);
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