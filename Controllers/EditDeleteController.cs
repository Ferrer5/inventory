using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using inventoryweb.Models;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/editdelete")]
public class EditDeleteController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly string? _connStr;

    private static readonly HashSet<string> CoreTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "monitor", "keyboard", "mouse", "lan", "avrs", "hdmi", "powercord", "pc_set"
    };

    public EditDeleteController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _connStr = configuration.GetConnectionString("DefaultConnection");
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

        if (CoreTypes.Contains(item.Name ?? ""))
            return BadRequest("Core types cannot be deleted.");

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        var typeName = item.Name;

        // drop the actual table
        await new MySqlCommand(
            $"DROP TABLE IF EXISTS `{typeName}`", conn).ExecuteNonQueryAsync();

        // remove from type_peri
        var delTypePeri = new MySqlCommand(
            "DELETE FROM type_peri WHERE LOWER(type) = LOWER(@type)", conn);
        delTypePeri.Parameters.AddWithValue("@type", typeName);
        await delTypePeri.ExecuteNonQueryAsync();

        // remove from borrowlist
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