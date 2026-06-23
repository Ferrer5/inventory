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

    public EditDeleteController(
        AppDbContext context,
        IConfiguration configuration)
    {
        _context = context;
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }

    // ─────────────────────────────
    // ACTIVITY LOGGER
    // ─────────────────────────────
    private async Task LogActivity(string action, string description)
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        using var cmd = new MySqlCommand(@"
            INSERT INTO activity_log (description, action, time)
            VALUES (@description, @action, NOW())
        ", conn);

        cmd.Parameters.AddWithValue("@description", description);
        cmd.Parameters.AddWithValue("@action", action.ToUpper());

        await cmd.ExecuteNonQueryAsync();
    }

    // ─────────────────────────────
    // CHECK CORE TYPE
    // Reads iscoretype directly from type_peri.
    // iscoretype = 1 → core (not deletable)
    // iscoretype = 0 → dynamic (deletable)
    // "units" is always core (not in type_peri)
    // ─────────────────────────────
    private async Task<bool> IsCoreType(string typeName, MySqlConnection conn)
    {
        if (typeName.Equals("units", StringComparison.OrdinalIgnoreCase))
            return true;

        using var cmd = new MySqlCommand(
            "SELECT iscoretype FROM type_peri WHERE LOWER(type) = LOWER(@type) LIMIT 1",
            conn);
        cmd.Parameters.AddWithValue("@type", typeName);

        var result = await cmd.ExecuteScalarAsync();
        if (result == null || result == DBNull.Value) return false;

        return Convert.ToInt32(result) == 1;
    }

    // ─────────────────────────────
    // EDIT
    // ─────────────────────────────
    [HttpPut("{id}/edit")]
    public async Task<IActionResult> Edit(
        int id,
        [FromForm] EditBorrowlistDto dto)
    {
        var item = await _context.Borrowlists.FindAsync(id);

        if (item == null)
            return NotFound();

        if (!string.IsNullOrWhiteSpace(dto.DisplayName))
        {
            item.DisplayName = dto.DisplayName.Trim();

            using var conn = new MySqlConnection(_connStr);
            await conn.OpenAsync();

            var updateTypePeri = new MySqlCommand(
                @"UPDATE type_peri 
                  SET display_name = @display 
                  WHERE LOWER(type) = LOWER(@type)",
                conn);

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

        await LogActivity("UPDATE", $"Borrowlist type '{item.Name}' was updated");

        return Ok(new { message = "Updated successfully." });
    }

    // ─────────────────────────────
    // DELETE
    // Also drops the u{type} mapping table and removes units.{type}_id slot column
    // ─────────────────────────────
    [HttpDelete("{id}/delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.Borrowlists.FindAsync(id);

        if (item == null)
            return NotFound();

        var typeName = item.Name ?? "";

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        // Prevent deleting core types
        if (await IsCoreType(typeName, conn))
            return BadRequest("Core types cannot be deleted.");

        var safeType    = typeName.Replace("`", "``");
        var safeMapping = $"u{safeType}";
        var safeSlotCol = $"{safeType}_id";

        // DROP mapping table u{type}
        await new MySqlCommand(
            $"DROP TABLE IF EXISTS `{safeMapping}`", conn)
            .ExecuteNonQueryAsync();

        // DROP item table
        await new MySqlCommand(
            $"DROP TABLE IF EXISTS `{safeType}`", conn)
            .ExecuteNonQueryAsync();

        // DROP slot column from units (safe if not exists)
        try
        {
            await new MySqlCommand(
                $"ALTER TABLE units DROP COLUMN IF EXISTS `{safeSlotCol}`", conn)
                .ExecuteNonQueryAsync();
        }
        catch { /* ignore if column doesn't exist */ }

        // DELETE FROM type_peri
        var delTypePeri = new MySqlCommand(
            "DELETE FROM type_peri WHERE LOWER(type) = LOWER(@type)", conn);
        delTypePeri.Parameters.AddWithValue("@type", typeName);
        await delTypePeri.ExecuteNonQueryAsync();

        // DELETE FROM borrowlist
        _context.Borrowlists.Remove(item);
        await _context.SaveChangesAsync();

        await LogActivity("DELETE", $"Borrowlist type '{typeName}' and its mapping table deleted");

        return Ok(new { message = $"Type '{typeName}' deleted successfully." });
    }
}

public class EditBorrowlistDto
{
    public string?    DisplayName { get; set; }
    public IFormFile? Pic         { get; set; }
}