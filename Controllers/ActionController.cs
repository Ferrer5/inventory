using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ActionController : ControllerBase
{
    private readonly string? _connStr;

    public ActionController(IConfiguration configuration)
    {
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }

    [HttpDelete("delete/{type}/{id}")]
    public async Task<IActionResult> DeleteItem(string type, int id)
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        // Validate type exists in type_peri to prevent SQL injection
        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE type = @type", connection);
        typeCheck.Parameters.AddWithValue("@type", type.ToLower());
        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());
        if (exists == 0) return BadRequest("Unknown type");

        var cmd = new MySqlCommand(
            $"DELETE FROM `{type.ToLower()}` WHERE id = @id", connection);
        cmd.Parameters.AddWithValue("@id", id);
        var affected = await cmd.ExecuteNonQueryAsync();

        if (affected == 0) return NotFound("Item not found");
        return Ok(new { message = "Item deleted successfully." });
    }

    [HttpPut("edit/{type}/{id}")]
    public async Task<IActionResult> EditItem(string type, int id, [FromBody] EditItemDto dto)
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        // Validate type
        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE type = @type", connection);
        typeCheck.Parameters.AddWithValue("@type", type.ToLower());
        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());
        if (exists == 0) return BadRequest("Unknown type");

        // Validate status if provided
        object? statusId = null;
        if (!string.IsNullOrEmpty(dto.Status))
        {
            var statusCmd = new MySqlCommand(
                "SELECT id FROM status WHERE LOWER(status) = LOWER(@status)", connection);
            statusCmd.Parameters.AddWithValue("@status", dto.Status);
            statusId = await statusCmd.ExecuteScalarAsync();
            if (statusId == null) return BadRequest("Invalid status");
        }

        // Build update dynamically — only update fields that were provided
        var setClauses = new List<string>();
        var cmd = new MySqlCommand();
        cmd.Connection = connection;

        if (!string.IsNullOrEmpty(dto.Tag))
        {
            setClauses.Add("tag = @tag");
            cmd.Parameters.AddWithValue("@tag", dto.Tag);
        }

        if (dto.Serial != null) // null means "don't touch", empty string means "clear it"
        {
            setClauses.Add("serialno = @serial");
            cmd.Parameters.AddWithValue("@serial", 
                string.IsNullOrEmpty(dto.Serial) ? DBNull.Value : dto.Serial);
        }

        if (statusId != null)
        {
            setClauses.Add("status_id = @statusId");
            cmd.Parameters.AddWithValue("@statusId", statusId);
        }

        if (!string.IsNullOrEmpty(dto.Building))
        {
            setClauses.Add("building = @building");
            cmd.Parameters.AddWithValue("@building", dto.Building);
        }

        if (!string.IsNullOrEmpty(dto.Room))
        {
            setClauses.Add("room = @room");
            cmd.Parameters.AddWithValue("@room", dto.Room);
        }

        if (dto.From != null)
        {
            setClauses.Add("`from` = @from");
            cmd.Parameters.AddWithValue("@from", 
                string.IsNullOrEmpty(dto.From) ? DBNull.Value : dto.From);
        }

        if (setClauses.Count == 0) return BadRequest("No fields to update");

        cmd.CommandText = $"UPDATE `{type.ToLower()}` SET {string.Join(", ", setClauses)} WHERE id = @id";
        cmd.Parameters.AddWithValue("@id", id);

        var affected = await cmd.ExecuteNonQueryAsync();
        if (affected == 0) return NotFound("Item not found");

        return Ok(new { message = "Item updated successfully." });
    }
}

public class EditItemDto
{
    public string? Tag      { get; set; }
    public string? Serial   { get; set; }
    public string? Status   { get; set; }
    public string? Building { get; set; }
    public string? Room     { get; set; }
    public string? From     { get; set; }
}