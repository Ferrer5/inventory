using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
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

    private static string EscapeSqlString(string value) => value.Replace("'", "''");

    private static string EscapeIdentifier(string value) => value.Replace("`", "``");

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
            SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'units'
            AND COLUMN_NAME IN ({inList})
            LIMIT 1", connection))
        {
            directColumn = (await colCmd.ExecuteScalarAsync())?.ToString();
        }

        using (var colCmd = new MySqlCommand($@"
            SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'peripernalia'
            AND COLUMN_NAME IN ({inList})
            LIMIT 1", connection))
        {
            periColumn = (await colCmd.ExecuteScalarAsync())?.ToString();
        }

        return (directColumn, periColumn);
    }

    [HttpGet("edit-options")]
    public async Task<IActionResult> GetEditOptions()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var buildings = new List<object>();
        using (var cmd = new MySqlCommand("SELECT id, name FROM building ORDER BY name", connection))
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                buildings.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["name"]?.ToString() });
        }

        var rooms = new List<object>();
        using (var cmd = new MySqlCommand("SELECT id, name FROM room ORDER BY name", connection))
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                rooms.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["name"]?.ToString() });
        }

        var froms = new List<object>();
        using (var cmd = new MySqlCommand("SELECT id, source FROM `from` ORDER BY source", connection))
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                froms.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["source"]?.ToString() });
        }

        return Ok(new { buildings, rooms, froms });
    }

    [HttpDelete("delete/{type}/{id}")]
    public async Task<IActionResult> DeleteItem(string type, int id)
    {
        var normalizedType = type.ToLower();
    
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();
    
        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE type = @type", connection);
        typeCheck.Parameters.AddWithValue("@type", normalizedType);
        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());
        if (exists == 0) return BadRequest("Unknown type");
    
        var (directColumn, periColumn) = await GetLinkColumns(connection, normalizedType);
    
        using var transaction = await connection.BeginTransactionAsync();
        try
        {
            // ── 1. Get locid AND from of the item before deleting ─────────────
            int? itemLocId = null;
            int? itemFromId = null;
            using (var locQuery = new MySqlCommand(
                $"SELECT locid, `from` FROM `{EscapeIdentifier(normalizedType)}` WHERE id = @id",
                connection, (MySqlTransaction)transaction))
            {
                locQuery.Parameters.AddWithValue("@id", id);
                using var r = await locQuery.ExecuteReaderAsync();
                if (await r.ReadAsync())
                {
                    itemLocId  = r.IsDBNull(0) ? null : r.GetInt32(0);
                    itemFromId = r.IsDBNull(1) ? null : r.GetInt32(1);
                }
            }
    
            // ── 2. Detach from units if direct FK ─────────────────────────────
            if (!string.IsNullOrEmpty(directColumn))
            {
                var detachCmd = new MySqlCommand(
                    $"UPDATE units SET `{EscapeIdentifier(directColumn)}` = NULL WHERE `{EscapeIdentifier(directColumn)}` = @id",
                    connection, (MySqlTransaction)transaction);
                detachCmd.Parameters.AddWithValue("@id", id);
                await detachCmd.ExecuteNonQueryAsync();
            }
    
            // ── 3. Detach from peripernalia if peri FK ────────────────────────
            if (!string.IsNullOrEmpty(periColumn))
            {
                var detachCmd = new MySqlCommand(
                    $"UPDATE peripernalia SET `{EscapeIdentifier(periColumn)}` = NULL WHERE `{EscapeIdentifier(periColumn)}` = @id",
                    connection, (MySqlTransaction)transaction);
                detachCmd.Parameters.AddWithValue("@id", id);
                await detachCmd.ExecuteNonQueryAsync();
            }
    
            // ── 4. Delete the item ────────────────────────────────────────────
            var deleteCmd = new MySqlCommand(
                $"DELETE FROM `{EscapeIdentifier(normalizedType)}` WHERE id = @id",
                connection, (MySqlTransaction)transaction);
            deleteCmd.Parameters.AddWithValue("@id", id);
            var affected = await deleteCmd.ExecuteNonQueryAsync();
    
            if (affected == 0)
            {
                await transaction.RollbackAsync();
                return NotFound("Item not found");
            }
    
            // ── 5. Load all type table names once (used by steps 5 & 6) ──────
            var typeNames = new List<string>();
            using (var typesCmd = new MySqlCommand(
                "SELECT type FROM type_peri WHERE type IS NOT NULL",
                connection, (MySqlTransaction)transaction))
            using (var typesReader = await typesCmd.ExecuteReaderAsync())
            {
                while (await typesReader.ReadAsync())
                    typeNames.Add(typesReader.GetString(0));
            }
    
            // ── 6. Clean up loc row if no other rows reference it ─────────────
            if (itemLocId.HasValue)
            {
                bool locStillUsed = false;
    
                using (var chkCmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM units WHERE locid = @locid",
                    connection, (MySqlTransaction)transaction))
                {
                    chkCmd.Parameters.AddWithValue("@locid", itemLocId.Value);
                    locStillUsed = Convert.ToInt32(await chkCmd.ExecuteScalarAsync()) > 0;
                }
    
                if (!locStillUsed)
                {
                    foreach (var t in typeNames)
                    {
                        if (locStillUsed) break;
                        if (t == normalizedType) continue;
    
                        using var colCheck = new MySqlCommand($@"
                            SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
                            WHERE TABLE_SCHEMA = DATABASE()
                            AND TABLE_NAME = '{EscapeSqlString(t)}'
                            AND COLUMN_NAME = 'locid'",
                            connection, (MySqlTransaction)transaction);
    
                        if (Convert.ToInt32(await colCheck.ExecuteScalarAsync()) == 0) continue;
    
                        using var chkCmd = new MySqlCommand(
                            $"SELECT COUNT(*) FROM `{EscapeIdentifier(t)}` WHERE locid = @locid",
                            connection, (MySqlTransaction)transaction);
                        chkCmd.Parameters.AddWithValue("@locid", itemLocId.Value);
                        locStillUsed = Convert.ToInt32(await chkCmd.ExecuteScalarAsync()) > 0;
                    }
                }
    
                if (!locStillUsed)
                {
                    using var deleteLocCmd = new MySqlCommand(
                        "DELETE FROM loc WHERE id = @locid",
                        connection, (MySqlTransaction)transaction);
                    deleteLocCmd.Parameters.AddWithValue("@locid", itemLocId.Value);
                    await deleteLocCmd.ExecuteNonQueryAsync();
                }
            }
    
            // ── 7. Clean up `from` row if no other rows reference it ──────────
            if (itemFromId.HasValue)
            {
                bool fromStillUsed = false;
    
                foreach (var t in typeNames)
                {
                    if (fromStillUsed) break;
                    if (t == normalizedType) continue;
    
                    using var colCheck = new MySqlCommand($@"
                        SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
                        WHERE TABLE_SCHEMA = DATABASE()
                        AND TABLE_NAME = '{EscapeSqlString(t)}'
                        AND COLUMN_NAME = 'from'",
                        connection, (MySqlTransaction)transaction);
    
                    if (Convert.ToInt32(await colCheck.ExecuteScalarAsync()) == 0) continue;
    
                    using var chkCmd = new MySqlCommand(
                        $"SELECT COUNT(*) FROM `{EscapeIdentifier(t)}` WHERE `from` = @fromId",
                        connection, (MySqlTransaction)transaction);
                    chkCmd.Parameters.AddWithValue("@fromId", itemFromId.Value);
                    fromStillUsed = Convert.ToInt32(await chkCmd.ExecuteScalarAsync()) > 0;
                }
    
                if (!fromStillUsed)
                {
                    using var deleteFromCmd = new MySqlCommand(
                        "DELETE FROM `from` WHERE id = @fromId",
                        connection, (MySqlTransaction)transaction);
                    deleteFromCmd.Parameters.AddWithValue("@fromId", itemFromId.Value);
                    await deleteFromCmd.ExecuteNonQueryAsync();
                }
            }
    
            await transaction.CommitAsync();
        }
        catch (MySqlException ex)
        {
            await transaction.RollbackAsync();
            return Conflict(new { message = "Failed to delete item.", detail = ex.Message });
        }
    
        return Ok(new { message = "Item deleted successfully." });
    }

    [HttpPut("edit/{type}/{id}")]
    public async Task<IActionResult> EditItem(string type, int id, [FromBody] EditItemDto dto)
    {
        var normalizedType = type.ToLower();

        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE type = @type", connection);
        typeCheck.Parameters.AddWithValue("@type", normalizedType);
        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());
        if (exists == 0) return BadRequest("Unknown type");

        object? statusId = null;
        if (!string.IsNullOrEmpty(dto.Status))
        {
            var statusCmd = new MySqlCommand(
                "SELECT id FROM status WHERE LOWER(status) = LOWER(@status)", connection);
            statusCmd.Parameters.AddWithValue("@status", dto.Status);
            statusId = await statusCmd.ExecuteScalarAsync();
            if (statusId == null) return BadRequest("Invalid status");
        }

        var (directColumn, periColumn) = await GetLinkColumns(connection, normalizedType);
        int? unitId = null;

        if (!string.IsNullOrEmpty(directColumn))
        {
            using var unitCmd = new MySqlCommand(
                $"SELECT id FROM units WHERE `{EscapeIdentifier(directColumn)}` = @id LIMIT 1",
                connection);
            unitCmd.Parameters.AddWithValue("@id", id);
            var result = await unitCmd.ExecuteScalarAsync();
            if (result != null) unitId = Convert.ToInt32(result);
        }
        else if (!string.IsNullOrEmpty(periColumn))
        {
            using var unitCmd = new MySqlCommand(
                $"SELECT u.id FROM units u JOIN peripernalia pr ON u.peri_id = pr.id WHERE pr.`{EscapeIdentifier(periColumn)}` = @id LIMIT 1",
                connection);
            unitCmd.Parameters.AddWithValue("@id", id);
            var result = await unitCmd.ExecuteScalarAsync();
            if (result != null) unitId = Convert.ToInt32(result);
        }

        int? locId = null;
        if (dto.BuildingId.HasValue && dto.RoomId.HasValue)
        {
            using var locCmd = new MySqlCommand(
                "SELECT id FROM loc WHERE buildingid = @buildingId AND roomid = @roomId LIMIT 1",
                connection);
            locCmd.Parameters.AddWithValue("@buildingId", dto.BuildingId.Value);
            locCmd.Parameters.AddWithValue("@roomId", dto.RoomId.Value);
            var existingLocId = await locCmd.ExecuteScalarAsync();

            if (existingLocId != null)
            {
                locId = Convert.ToInt32(existingLocId);
            }
            else
            {
                using var insertLocCmd = new MySqlCommand(
                    "INSERT INTO loc (buildingid, roomid) VALUES (@buildingId, @roomId); SELECT LAST_INSERT_ID();",
                    connection);
                insertLocCmd.Parameters.AddWithValue("@buildingId", dto.BuildingId.Value);
                insertLocCmd.Parameters.AddWithValue("@roomId", dto.RoomId.Value);
                locId = Convert.ToInt32(await insertLocCmd.ExecuteScalarAsync());
            }
        }

        var setClauses = new List<string>();
        var cmd = new MySqlCommand { Connection = connection };

        if (!string.IsNullOrEmpty(dto.Tag))
        {
            setClauses.Add("tag = @tag");
            cmd.Parameters.AddWithValue("@tag", dto.Tag);
        }

        if (dto.Serial != null)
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

        if (dto.FromId.HasValue)
        {
            setClauses.Add("`from` = @from");
            cmd.Parameters.AddWithValue("@from", dto.FromId.Value);
        }

        if (locId.HasValue && !unitId.HasValue)
        {
            setClauses.Add("locid = @locid");
            cmd.Parameters.AddWithValue("@locid", locId.Value);
        }

        if (setClauses.Count == 0 && !locId.HasValue) return BadRequest("No fields to update");

        var affected = 1;
        if (setClauses.Count > 0)
        {
            cmd.CommandText = $"UPDATE `{EscapeIdentifier(normalizedType)}` SET {string.Join(", ", setClauses)} WHERE id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            affected = await cmd.ExecuteNonQueryAsync();
        }

        if (affected == 0) return NotFound("Item not found");

        if (locId.HasValue && unitId.HasValue)
        {
            using var unitLocCmd = new MySqlCommand(
                "UPDATE units SET locid = @locid WHERE id = @unitId",
                connection);
            unitLocCmd.Parameters.AddWithValue("@locid", locId.Value);
            unitLocCmd.Parameters.AddWithValue("@unitId", unitId.Value);
            await unitLocCmd.ExecuteNonQueryAsync();
        }

        return Ok(new { message = "Item updated successfully." });
    }

    [HttpPost("defect-info")]
    public async Task<IActionResult> AddDefectInfo([FromBody] DefectInfoDto dto)
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var cmd = new MySqlCommand(@"
            INSERT INTO defective_info (date, text, type, itemid)
            VALUES (@date, @text, @type, @itemid)", connection);

        cmd.Parameters.AddWithValue("@date", dto.Date);
        cmd.Parameters.AddWithValue("@text", dto.Text);
        cmd.Parameters.AddWithValue("@type", dto.Type);
        cmd.Parameters.AddWithValue("@itemid", dto.ItemId);

        await cmd.ExecuteNonQueryAsync();
        return Ok();
    }


}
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
    public DateTime Date   { get; set; }
    public string   Text   { get; set; } = "";
    public string   Type   { get; set; } = "";  // table name e.g. "avr", "hdmi"
    public int      ItemId { get; set; }
}
