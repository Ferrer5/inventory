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
    // Reads iscoretype directly from type_peri.
    // iscoretype = 1 → core (not deletable)
    // iscoretype = 0 → dynamic (deletable)
    // "units" is always treated as core (it's not in type_peri)
    // ─────────────────────────────
    private async Task<HashSet<string>> GetCoreTypesAsync(MySqlConnection conn)
    {
        var coreTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // "units" / "PC-Set" is always core
        coreTypes.Add("units");

        using var cmd = new MySqlCommand(
            "SELECT type FROM type_peri WHERE iscoretype = 1 AND type IS NOT NULL",
            conn);

        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            coreTypes.Add(reader.GetString(0));

        return coreTypes;
    }

    // ─────────────────────────────
    // SYNC BORROW LIST
    // ─────────────────────────────
    private async Task SyncBorrowList(MySqlConnection connection)
    {
        // ── 1. Get all types + metadata from type_peri ────────────
        var typeNames = new List<(string type, string displayName)>();

        using var typesQuery = new MySqlCommand(@"
            SELECT type, COALESCE(display_name, type)
            FROM type_peri
            WHERE type IS NOT NULL", connection);

        using var reader = await typesQuery.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            typeNames.Add((reader.GetString(0), reader.GetString(1)));
        reader.Close();

        if (typeNames.Count == 0) return;

        // ── 2. Get current borrowlist quantities in ONE query ──────
        var currentQuantities = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        using var currentCmd = new MySqlCommand(
            "SELECT name, quantity FROM borrowlist", connection);
        using var currentReader = await currentCmd.ExecuteReaderAsync();
        while (await currentReader.ReadAsync())
            currentQuantities[currentReader.GetString(0)] = currentReader.GetInt32(1);
        currentReader.Close();

        // ── 3. Count each type table, skip if unchanged ────────────
        var changedRows = new List<(string type, string displayName, int cnt)>();

        foreach (var (type, displayName) in typeNames)
        {
            using var countCmd = new MySqlCommand(
                $"SELECT COUNT(*) FROM `{type}` WHERE status_id = 2", connection);
            var cnt = Convert.ToInt32(await countCmd.ExecuteScalarAsync());

            if (!currentQuantities.TryGetValue(type, out var existing) || existing != cnt)
                changedRows.Add((type, displayName, cnt));
        }

        // units / PC-Set
        using var unitsCmd = new MySqlCommand(
            "SELECT COUNT(*) FROM units WHERE status_id = 2", connection);
        var unitsCnt = Convert.ToInt32(await unitsCmd.ExecuteScalarAsync());
        if (!currentQuantities.TryGetValue("units", out var unitsExisting) || unitsExisting != unitsCnt)
            changedRows.Add(("units", "PC-Set", unitsCnt));

        if (changedRows.Count == 0) return;

        // ── 4. Upsert only changed rows ────────────────────────────
        foreach (var (type, displayName, cnt) in changedRows)
        {
            using var updateCmd = new MySqlCommand(@"
                UPDATE borrowlist
                SET quantity = @cnt, display_name = @displayName, availability = IF(@cnt > 0, 1, 0)
                WHERE name = @name", connection);

            updateCmd.Parameters.AddWithValue("@cnt",         cnt);
            updateCmd.Parameters.AddWithValue("@displayName", displayName);
            updateCmd.Parameters.AddWithValue("@name",        type);

            var affected = await updateCmd.ExecuteNonQueryAsync();

            if (affected == 0)
            {
                using var insertCmd = new MySqlCommand(@"
                    INSERT INTO borrowlist (name, display_name, quantity, availability)
                    VALUES (@name, @displayName, @cnt, @availability)", connection);

                insertCmd.Parameters.AddWithValue("@name",         type);
                insertCmd.Parameters.AddWithValue("@displayName",  displayName);
                insertCmd.Parameters.AddWithValue("@cnt",          cnt);
                insertCmd.Parameters.AddWithValue("@availability", cnt > 0 ? 1 : 0);

                await insertCmd.ExecuteNonQueryAsync();
            }
        }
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

        // Get core types from type_peri.iscoretype — no INFORMATION_SCHEMA needed
        var coreTypes = await GetCoreTypesAsync(connection);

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
            // is_deletable = true only if NOT a core type
            is_deletable = !coreTypes.Contains(i.raw_name ?? ""),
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

        await LogActivity(connection, "INSERT", "Test activity log created");

        return Ok(new { message = "Test log inserted successfully." });
    }
}