using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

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

    // ─────────────────────────────
    // HELPERS
    // ─────────────────────────────

    private static string EscapeSqlString(string value)
        => value.Replace("'", "''");

    private static string EscapeIdentifier(string value)
        => value.Replace("`", "``");

    private static IEnumerable<string> FkCandidates(string type)
    {
        yield return $"{type}_id";

        if (type.EndsWith("s", StringComparison.OrdinalIgnoreCase) && type.Length > 1)
            yield return $"{type[..^1]}_id";
    }

    private static async Task<(string? directColumn, string? periColumn)> GetLinkColumns(
        MySqlConnection connection,
        string normalizedType)
    {
        var candidateColumns = FkCandidates(normalizedType).ToList();
        var inList = string.Join(",", candidateColumns.Select(c => $"'{EscapeSqlString(c)}'"));

        string? directColumn = null;
        string? periColumn = null;

        using (var colCmd = new MySqlCommand($@"
            SELECT COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
            AND TABLE_NAME = 'units'
            AND COLUMN_NAME IN ({inList})
            LIMIT 1
        ", connection))
        {
            directColumn = (await colCmd.ExecuteScalarAsync())?.ToString();
        }

        using (var colCmd = new MySqlCommand($@"
            SELECT COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
            AND TABLE_NAME = 'peripernalia'
            AND COLUMN_NAME IN ({inList})
            LIMIT 1
        ", connection))
        {
            periColumn = (await colCmd.ExecuteScalarAsync())?.ToString();
        }

        return (directColumn, periColumn);
    }

    // ─────────────────────────────
    // ACTIVITY LOGGER
    // ─────────────────────────────

    private async Task LogActivity(
        MySqlConnection connection,
        MySqlTransaction transaction,
        string action,
        string description)
    {
        using var cmd = new MySqlCommand(@"
            INSERT INTO activity_log (description, action, time)
            VALUES (@description, @action, NOW())
        ", connection, transaction);

        cmd.Parameters.AddWithValue("@description", description);
        cmd.Parameters.AddWithValue("@action", action);

        await cmd.ExecuteNonQueryAsync();
    }

    // ─────────────────────────────
    // DELETE ITEM
    // ─────────────────────────────

    [HttpDelete("delete/{type}/{id}")]
    public async Task<IActionResult> DeleteItem(string type, int id)
    {
        var normalizedType = type.ToLower();

        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE type = @type",
            connection);

        typeCheck.Parameters.AddWithValue("@type", normalizedType);

        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());

        if (exists == 0)
            return BadRequest("Unknown type");

        var (directColumn, periColumn) =
            await GetLinkColumns(connection, normalizedType);

        using var transaction = await connection.BeginTransactionAsync();

        try
        {
            // DETACH FROM UNITS
            if (!string.IsNullOrEmpty(directColumn))
            {
                var detachCmd = new MySqlCommand(
                    $@"UPDATE units 
                       SET `{EscapeIdentifier(directColumn)}` = NULL
                       WHERE `{EscapeIdentifier(directColumn)}` = @id",
                    connection,
                    (MySqlTransaction)transaction);

                detachCmd.Parameters.AddWithValue("@id", id);

                await detachCmd.ExecuteNonQueryAsync();

                await LogActivity(
                    connection,
                    (MySqlTransaction)transaction,
                    "UPDATE",
                    $"{normalizedType.ToUpper()} ID {id} detached from UNITS");
            }

            // DETACH FROM PERIPERNALIA
            if (!string.IsNullOrEmpty(periColumn))
            {
                var detachCmd = new MySqlCommand(
                    $@"UPDATE peripernalia
                       SET `{EscapeIdentifier(periColumn)}` = NULL
                       WHERE `{EscapeIdentifier(periColumn)}` = @id",
                    connection,
                    (MySqlTransaction)transaction);

                detachCmd.Parameters.AddWithValue("@id", id);

                await detachCmd.ExecuteNonQueryAsync();

                await LogActivity(
                    connection,
                    (MySqlTransaction)transaction,
                    "UPDATE",
                    $"{normalizedType.ToUpper()} ID {id} detached from PERIPERNALIA");
            }

            // DELETE ITEM
            var cmd = new MySqlCommand(
                $@"DELETE FROM `{EscapeIdentifier(normalizedType)}`
                   WHERE id = @id",
                connection,
                (MySqlTransaction)transaction);

            cmd.Parameters.AddWithValue("@id", id);

            var affected = await cmd.ExecuteNonQueryAsync();

            if (affected == 0)
            {
                await transaction.RollbackAsync();
                return NotFound("Item not found");
            }

            // 🔥 DELETE LOG
            await LogActivity(
                connection,
                (MySqlTransaction)transaction,
                "DELETE",
                $"{normalizedType.ToUpper()} ID {id} was deleted");

            await transaction.CommitAsync();
        }
        catch (MySqlException ex)
        {
            await transaction.RollbackAsync();

            return Conflict(new
            {
                message = "Failed to delete item.",
                detail = ex.Message
            });
        }

        return Ok(new
        {
            message = "Item deleted successfully."
        });
    }

    // ─────────────────────────────
    // EDIT ITEM
    // ─────────────────────────────

    [HttpPut("edit/{type}/{id}")]
    public async Task<IActionResult> EditItem(
        string type,
        int id,
        [FromBody] EditItemDto dto)
    {
        var normalizedType = type.ToLower();

        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        using var transaction = await connection.BeginTransactionAsync();

        try
        {
            var typeCheck = new MySqlCommand(
                "SELECT COUNT(*) FROM type_peri WHERE type = @type",
                connection,
                (MySqlTransaction)transaction);

            typeCheck.Parameters.AddWithValue("@type", normalizedType);

            var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());

            if (exists == 0)
                return BadRequest("Unknown type");

            object? statusId = null;

            if (!string.IsNullOrEmpty(dto.Status))
            {
                var statusCmd = new MySqlCommand(
                    "SELECT id FROM status WHERE LOWER(status) = LOWER(@status)",
                    connection,
                    (MySqlTransaction)transaction);

                statusCmd.Parameters.AddWithValue("@status", dto.Status);

                statusId = await statusCmd.ExecuteScalarAsync();
            }

            var setClauses = new List<string>();

            var cmd = new MySqlCommand
            {
                Connection = connection,
                Transaction = (MySqlTransaction)transaction
            };

            // TAG
            if (!string.IsNullOrEmpty(dto.Tag))
            {
                setClauses.Add("tag = @tag");
                cmd.Parameters.AddWithValue("@tag", dto.Tag);
            }

            // SERIAL
            if (dto.Serial != null)
            {
                setClauses.Add("serialno = @serial");

                cmd.Parameters.AddWithValue(
                    "@serial",
                    string.IsNullOrEmpty(dto.Serial)
                        ? DBNull.Value
                        : dto.Serial);
            }

            // STATUS
            if (statusId != null)
            {
                setClauses.Add("status_id = @statusId");
                cmd.Parameters.AddWithValue("@statusId", statusId);
            }

            // FROM
            if (dto.FromId.HasValue)
            {
                setClauses.Add("`from` = @from");
                cmd.Parameters.AddWithValue("@from", dto.FromId.Value);
            }

            if (setClauses.Count == 0)
                return BadRequest("No fields to update");

            cmd.CommandText = $@"
                UPDATE `{EscapeIdentifier(normalizedType)}`
                SET {string.Join(", ", setClauses)}
                WHERE id = @id
            ";

            cmd.Parameters.AddWithValue("@id", id);

            var affected = await cmd.ExecuteNonQueryAsync();

            if (affected == 0)
            {
                await transaction.RollbackAsync();
                return NotFound("Item not found");
            }

            // 🔥 UPDATE LOG
            await LogActivity(
                connection,
                (MySqlTransaction)transaction,
                "UPDATE",
                $"{normalizedType.ToUpper()} ID {id} was updated");

            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();

            return StatusCode(500, ex.Message);
        }

        return Ok(new
        {
            message = "Item updated successfully."
        });
    }
}

// ─────────────────────────────
// DTOs
// ─────────────────────────────

public class EditItemDto
{
    public string? Tag { get; set; }
    public string? Serial { get; set; }
    public string? Status { get; set; }
    public int? BuildingId { get; set; }
    public int? RoomId { get; set; }
    public int? FromId { get; set; }
}

public class DefectInfoDto
{
    public DateTime Date { get; set; }
    public string Text { get; set; } = "";
    public string Type { get; set; } = "";
    public int ItemId { get; set; }
}