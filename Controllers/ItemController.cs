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

    // ─────────────────────────────
    // ACTIVITY LOGGER
    // ─────────────────────────────
    private async Task LogActivity(
        MySqlConnection connection,
        string action,
        string description)
    {
        using var cmd = new MySqlCommand(@"
            INSERT INTO activity_log (description, action, time)
            VALUES (@description, @action, NOW())
        ", connection);

        cmd.Parameters.AddWithValue("@description", description);
        cmd.Parameters.AddWithValue("@action", action.ToUpper());

        await cmd.ExecuteNonQueryAsync();
    }

    // ─────────────────────────────
    // CHECK CORE TYPE
    // ─────────────────────────────
    private async Task<HashSet<string>> GetUnitFkColumns(MySqlConnection conn)
    {
        var unitFkColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        using var cmd = new MySqlCommand(@"
            SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'units'", conn);

        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
            unitFkColumns.Add(reader.GetString(0));

        return unitFkColumns;
    }

    private bool IsCoreType(string name, HashSet<string> unitFkColumns)
    {
        if (name.Equals("units", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("sysunit", StringComparison.OrdinalIgnoreCase))
            return true;

        var candidates = name.Length > 1
            ? new[] { $"{name}_id", $"{name[..^1]}_id" }
            : new[] { $"{name}_id" };

        return candidates.Any(c => unitFkColumns.Contains(c));
    }

    // ─────────────────────────────
    // SYNC BORROW LIST
    // ─────────────────────────────
    private async Task SyncBorrowList(MySqlConnection connection)
    {
        var typeNames = new List<(string type, string displayName)>();

        var typesQuery = new MySqlCommand(
            "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE type IS NOT NULL",
            connection);

        using var reader = await typesQuery.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            typeNames.Add((
                reader.GetString(0),
                reader.GetString(1)
            ));
        }

        reader.Close();

        if (typeNames.Count == 0)
            return;

        // ── Build UNION query for all types ───────────────────
        var unionParts = typeNames.Select(t =>
            $"SELECT '{t.type}' AS type, '{t.displayName}' AS display_name, COUNT(*) AS cnt " +
            $"FROM `{t.type}` WHERE status_id = 2"
        ).ToList();

        // Add PC-Set from units
        unionParts.Add(
            "SELECT 'units' AS type, 'PC-Set' AS display_name, COUNT(*) AS cnt " +
            "FROM units WHERE status_id = 2"
        );

        var sql = $@"
            INSERT INTO borrowlist (name, display_name, quantity)
            SELECT type, display_name, cnt FROM (
                {string.Join(" UNION ALL ", unionParts)}
            ) AS counts
            ON DUPLICATE KEY UPDATE 
                quantity = VALUES(quantity),
                display_name = VALUES(display_name)";

        await new MySqlCommand(sql, connection)
            .ExecuteNonQueryAsync();

        await new MySqlCommand(@"
            UPDATE borrowlist 
            SET availability = CASE 
                WHEN quantity > 0 THEN 1 
                ELSE 0 
            END",
            connection)
            .ExecuteNonQueryAsync();
    }

    // ─────────────────────────────
    // GET ITEMS
    // ─────────────────────────────
    [HttpGet]
    public async Task<IActionResult> GetItems()
    {
        using var connection = new MySqlConnection(_connStr);

        await connection.OpenAsync();

        await SyncBorrowList(connection);

        var unitFkColumns = await GetUnitFkColumns(connection);

        var rawItems = await _context.Borrowlists
            .Select(i => new
            {
                id        = i.Id,
                raw_name  = i.Name,
                name      = i.DisplayName ?? i.Name,
                stock     = i.Quantity ?? 0,
                has_image = i.Pic != null
            })
            .OrderBy(i => i.name)
            .ToListAsync();

        var items = rawItems.Select(i => new
        {
            i.id,
            i.raw_name,
            i.name,
            i.stock,
            is_deletable = !IsCoreType(i.raw_name ?? "", unitFkColumns),
            i.has_image
        });

        return Ok(items);
    }

    // ─────────────────────────────
    // GET ITEM IMAGE
    // ─────────────────────────────
    [HttpGet("{id}/pic")]
    public async Task<IActionResult> GetItemPic(int id)
    {
        using var connection = new MySqlConnection(_connStr);

        await connection.OpenAsync();

        using var cmd = new MySqlCommand(
            "SELECT pic FROM borrowlist WHERE id = @id",
            connection);

        cmd.Parameters.AddWithValue("@id", id);

        cmd.CommandTimeout = 60;

        var result = await cmd.ExecuteScalarAsync();

        if (result == null || result == DBNull.Value)
            return NotFound();

        return File((byte[])result, "image/png");
    }

    // ─────────────────────────────
    // TEST LOG
    // ─────────────────────────────
    [HttpGet("testlog")]
    public async Task<IActionResult> TestLog()
    {
        using var connection = new MySqlConnection(_connStr);

        await connection.OpenAsync();

        await LogActivity(
            connection,
            "INSERT",
            "Test activity log created"
        );

        return Ok(new
        {
            message = "Test log inserted successfully."
        });
    }
}