using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ItemsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly string? _connStr;

    public ItemsController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }

    private async Task SyncBorrowList(MySqlConnection connection)
    {
        var typeNames = new List<(string type, string displayName)>();
        var typesQuery = new MySqlCommand(
            "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE type IS NOT NULL AND type != 'pc_set'", connection);
        using var reader = await typesQuery.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            typeNames.Add((reader.GetString(0), reader.GetString(1)));
        reader.Close();

        // ── sync peripheral items from type_peri ────────────────────────────
        if (typeNames.Count > 0)
        {
            var unionParts = typeNames.Select(t =>
                $"SELECT '{t.type}' AS type, '{t.displayName}' AS display_name, COUNT(*) AS cnt " +
                $"FROM `{t.type}` JOIN status ON `{t.type}`.status_id = status.id WHERE status.status = 'Inactive'"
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
        }

        // ── sync PC-Set count from units ─────────────────────────────────────
        var unitCount = new MySqlCommand(@"
            SELECT COUNT(*) FROM units u
            JOIN status s ON u.status_id = s.id
            WHERE s.status = 'Inactive'", connection);
        var count = Convert.ToInt32(await unitCount.ExecuteScalarAsync());

        var upsertUnit = new MySqlCommand(@"
            INSERT INTO borrowlist (name, display_name, quantity)
            VALUES ('pc_set', 'PC-Set', @count)
            ON DUPLICATE KEY UPDATE
                quantity     = @count,
                display_name = 'PC-Set'", connection);
        upsertUnit.Parameters.AddWithValue("@count", count);
        await upsertUnit.ExecuteNonQueryAsync();

        // ── update availability ──────────────────────────────────────────────
        await new MySqlCommand(@"
            UPDATE borrowlist 
            SET availability = CASE WHEN quantity > 0 THEN 1 ELSE 0 END",
            connection).ExecuteNonQueryAsync();
    }

    [HttpGet]
    public async Task<IActionResult> GetItems()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();
        await SyncBorrowList(connection);
    
        var coreTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "monitor", "keyboard", "mouse", "lan", "avrs", "hdmi", "powercord", "pc_set"
        };
    
        var items = await _context.Borrowlists
            .Select(i => new
            {
                id          = i.Id,
                raw_name    = i.Name,
                name        = i.DisplayName ?? i.Name,
                stock       = i.Quantity ?? 0,
                is_deletable = !coreTypes.Contains(i.Name ?? ""),
                image_url   = i.Pic != null
                    ? $"data:image/png;base64,{Convert.ToBase64String(i.Pic)}"
                    : null
            })
            .OrderBy(i => i.name)
            .ToListAsync();
    
        return Ok(items);
    }
}
//check test