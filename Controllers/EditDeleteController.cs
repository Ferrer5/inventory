using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using inventoryweb.Models;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/editdelete")]
public class EditDeleteController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly string? _connStr;

    public EditDeleteController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }

    // ── Dynamically determine if a type is a core/unit-linked type ────────
    private async Task<bool> IsCoreType(string typeName, MySqlConnection conn)
    {
        // units itself is always a core type
        if (typeName.Equals("units", StringComparison.OrdinalIgnoreCase)) return true;

        // check if this type has a FK column in units (e.g. monitor_id, keyboard_id)
        var candidates = typeName.Length > 1
            ? new[] { $"{typeName}_id", $"{typeName[..^1]}_id" }
            : new[] { $"{typeName}_id" };

        var inList = string.Join(",", candidates.Select(c => $"'{c.Replace("'", "''")}'"));

        using var cmd = new MySqlCommand($@"
            SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
            AND TABLE_NAME = 'units'
            AND COLUMN_NAME IN ({inList})", conn);

        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    [HttpPut("{id}/edit")]
    public async Task<IActionResult> Edit(int id, [FromForm] EditBorrowlistDto dto)
    {
        var item = await _context.Borrowlists.FindAsync(id);
        if (item == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(dto.DisplayName))
        {
            item.DisplayName = dto.DisplayName.Trim();

            // also update type_peri display_name
            using var conn = new MySqlConnection(_connStr);
            await conn.OpenAsync();
            var updateTypePeri = new MySqlCommand(
                "UPDATE type_peri SET display_name = @display WHERE LOWER(type) = LOWER(@type)", conn);
            updateTypePeri.Parameters.AddWithValue("@display", dto.DisplayName.Trim());
            updateTypePeri.Parameters.AddWithValue("@type", item.Name ?? "");
            await updateTypePeri.ExecuteNonQueryAsync();
        }

        if (dto.Pic != null && dto.Pic.Length > 0)
        {
            using var ms = new MemoryStream();
            await dto.Pic.CopyToAsync(ms);
            item.Pic = ms.ToArray();
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = "Updated successfully." });
    }

    [HttpDelete("{id}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.Borrowlists.FindAsync(id);
        if (item == null) return NotFound();

        var typeName = item.Name ?? "";

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        // ── Dynamically check if this is a core/unit-linked type ──────────
        if (await IsCoreType(typeName, conn))
            return BadRequest("Core types cannot be deleted.");

        // ── Drop the actual table ─────────────────────────────────────────
        await new MySqlCommand(
            $"DROP TABLE IF EXISTS `{typeName.Replace("`", "``")}`", conn)
            .ExecuteNonQueryAsync();

        // ── Remove from type_peri ─────────────────────────────────────────
        var delTypePeri = new MySqlCommand(
            "DELETE FROM type_peri WHERE LOWER(type) = LOWER(@type)", conn);
        delTypePeri.Parameters.AddWithValue("@type", typeName);
        await delTypePeri.ExecuteNonQueryAsync();

        // ── Remove from borrowlist ────────────────────────────────────────
        _context.Borrowlists.Remove(item);
        await _context.SaveChangesAsync();

        return Ok(new { message = $"Type '{typeName}' deleted successfully." });
    }
}

public class EditBorrowlistDto
{
    public string? DisplayName { get; set; }
    public IFormFile? Pic { get; set; }
}