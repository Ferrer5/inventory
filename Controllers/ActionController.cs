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
        string? periColumn   = null;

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
    // EDIT OPTIONS
    // ─────────────────────────────

    [HttpGet("edit-options")]
    public async Task<IActionResult> GetEditOptions()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var buildings = new List<object>();
        var rooms     = new List<object>();
        var froms     = new List<object>();

        using (var cmd = new MySqlCommand("SELECT id, name FROM building ORDER BY name", connection))
        using (var reader = await cmd.ExecuteReaderAsync())
            while (await reader.ReadAsync())
                buildings.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["name"].ToString() });

        using (var cmd = new MySqlCommand("SELECT id, name FROM room ORDER BY name", connection))
        using (var reader = await cmd.ExecuteReaderAsync())
            while (await reader.ReadAsync())
                rooms.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["name"].ToString() });

        using (var cmd = new MySqlCommand("SELECT id, source AS name FROM `from` ORDER BY source", connection))
        using (var reader = await cmd.ExecuteReaderAsync())
            while (await reader.ReadAsync())
                froms.Add(new { id = Convert.ToInt32(reader["id"]), name = reader["name"].ToString() });

        return Ok(new { buildings, rooms, froms });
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

        if (exists == 0) return BadRequest("Unknown type");

        var (directColumn, periColumn) = await GetLinkColumns(connection, normalizedType);

        using var transaction = await connection.BeginTransactionAsync();

        try
        {
            if (!string.IsNullOrEmpty(directColumn))
            {
                var detachCmd = new MySqlCommand(
                    $"UPDATE units SET `{EscapeIdentifier(directColumn)}` = NULL WHERE `{EscapeIdentifier(directColumn)}` = @id",
                    connection, (MySqlTransaction)transaction);
                detachCmd.Parameters.AddWithValue("@id", id);
                await detachCmd.ExecuteNonQueryAsync();

                await LogActivity(connection, (MySqlTransaction)transaction,
                    "UPDATE", $"{normalizedType.ToUpper()} ID {id} detached from UNITS");
            }

            if (!string.IsNullOrEmpty(periColumn))
            {
                var detachCmd = new MySqlCommand(
                    $"UPDATE peripernalia SET `{EscapeIdentifier(periColumn)}` = NULL WHERE `{EscapeIdentifier(periColumn)}` = @id",
                    connection, (MySqlTransaction)transaction);
                detachCmd.Parameters.AddWithValue("@id", id);
                await detachCmd.ExecuteNonQueryAsync();

                await LogActivity(connection, (MySqlTransaction)transaction,
                    "UPDATE", $"{normalizedType.ToUpper()} ID {id} detached from PERIPERNALIA");
            }

            var cmd = new MySqlCommand(
                $"DELETE FROM `{EscapeIdentifier(normalizedType)}` WHERE id = @id",
                connection, (MySqlTransaction)transaction);
            cmd.Parameters.AddWithValue("@id", id);
            var affected = await cmd.ExecuteNonQueryAsync();

            if (affected == 0)
            {
                await transaction.RollbackAsync();
                return NotFound("Item not found");
            }

            await LogActivity(connection, (MySqlTransaction)transaction,
                "DELETE", $"{normalizedType.ToUpper()} ID {id} was deleted");

            await transaction.CommitAsync();
        }
        catch (MySqlException ex)
        {
            await transaction.RollbackAsync();
            return Conflict(new { message = "Failed to delete item.", detail = ex.Message });
        }

        return Ok(new { message = "Item deleted successfully." });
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
                connection, (MySqlTransaction)transaction);
            typeCheck.Parameters.AddWithValue("@type", normalizedType);
            var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());

            if (exists == 0) return BadRequest("Unknown type");

            object? statusId = null;
            if (!string.IsNullOrEmpty(dto.Status))
            {
                var statusCmd = new MySqlCommand(
                    "SELECT id FROM status WHERE LOWER(status) = LOWER(@status)",
                    connection, (MySqlTransaction)transaction);
                statusCmd.Parameters.AddWithValue("@status", dto.Status);
                statusId = await statusCmd.ExecuteScalarAsync();
            }

            var setClauses = new List<string>();
            var cmd = new MySqlCommand
            {
                Connection  = connection,
                Transaction = (MySqlTransaction)transaction
            };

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

            // ── resolve from ─────────────────────────────────────────────────
            if (dto.FromId.HasValue)
            {
                setClauses.Add("`from` = @from");
                cmd.Parameters.AddWithValue("@from", dto.FromId.Value);
            }
            else if (!string.IsNullOrWhiteSpace(dto.NewFrom))
            {
                var existingFrom = new MySqlCommand(
                    "SELECT id FROM `from` WHERE LOWER(source) = LOWER(@source) LIMIT 1",
                    connection, (MySqlTransaction)transaction);
                existingFrom.Parameters.AddWithValue("@source", dto.NewFrom.Trim());
                var existingFromId = await existingFrom.ExecuteScalarAsync();

                int fromId;
                if (existingFromId != null)
                {
                    fromId = Convert.ToInt32(existingFromId);
                }
                else
                {
                    var insertFrom = new MySqlCommand(
                        "INSERT INTO `from` (source) VALUES (@source); SELECT LAST_INSERT_ID();",
                        connection, (MySqlTransaction)transaction);
                    insertFrom.Parameters.AddWithValue("@source", dto.NewFrom.Trim());
                    fromId = Convert.ToInt32(await insertFrom.ExecuteScalarAsync());
                }

                setClauses.Add("`from` = @from");
                cmd.Parameters.AddWithValue("@from", fromId);
            }

            // ── resolve building ──────────────────────────────────────────────
            int? buildingId = dto.BuildingId;

            if (buildingId == null && !string.IsNullOrWhiteSpace(dto.NewBuilding))
            {
                var existingBuilding = new MySqlCommand(
                    "SELECT id FROM building WHERE LOWER(name) = LOWER(@name) LIMIT 1",
                    connection, (MySqlTransaction)transaction);
                existingBuilding.Parameters.AddWithValue("@name", dto.NewBuilding.Trim());
                var existingBuildingId = await existingBuilding.ExecuteScalarAsync();

                if (existingBuildingId != null)
                {
                    buildingId = Convert.ToInt32(existingBuildingId);
                }
                else
                {
                    var insertBuilding = new MySqlCommand(
                        "INSERT INTO building (name) VALUES (@name); SELECT LAST_INSERT_ID();",
                        connection, (MySqlTransaction)transaction);
                    insertBuilding.Parameters.AddWithValue("@name", dto.NewBuilding.Trim());
                    buildingId = Convert.ToInt32(await insertBuilding.ExecuteScalarAsync());
                }
            }

            // ── resolve room ──────────────────────────────────────────────────
            int? roomId = dto.RoomId;

            if (roomId == null && !string.IsNullOrWhiteSpace(dto.NewRoom))
            {
                var existingRoom = new MySqlCommand(
                    "SELECT id FROM room WHERE LOWER(name) = LOWER(@name) LIMIT 1",
                    connection, (MySqlTransaction)transaction);
                existingRoom.Parameters.AddWithValue("@name", dto.NewRoom.Trim());
                var existingRoomId = await existingRoom.ExecuteScalarAsync();

                if (existingRoomId != null)
                {
                    roomId = Convert.ToInt32(existingRoomId);
                }
                else
                {
                    var insertRoom = new MySqlCommand(
                        "INSERT INTO room (name) VALUES (@name); SELECT LAST_INSERT_ID();",
                        connection, (MySqlTransaction)transaction);
                    insertRoom.Parameters.AddWithValue("@name", dto.NewRoom.Trim());
                    roomId = Convert.ToInt32(await insertRoom.ExecuteScalarAsync());
                }
            }

            // ── resolve locid from buildingId + roomId ────────────────────────
            if (buildingId.HasValue && roomId.HasValue)
            {
                var locCmd = new MySqlCommand(
                    "SELECT id FROM loc WHERE buildingid = @bid AND roomid = @rid LIMIT 1",
                    connection, (MySqlTransaction)transaction);
                locCmd.Parameters.AddWithValue("@bid", buildingId.Value);
                locCmd.Parameters.AddWithValue("@rid", roomId.Value);

                var locId = await locCmd.ExecuteScalarAsync();

                if (locId == null)
                {
                    var insertLoc = new MySqlCommand(
                        "INSERT INTO loc (buildingid, roomid) VALUES (@bid, @rid)",
                        connection, (MySqlTransaction)transaction);
                    insertLoc.Parameters.AddWithValue("@bid", buildingId.Value);
                    insertLoc.Parameters.AddWithValue("@rid", roomId.Value);
                    await insertLoc.ExecuteNonQueryAsync();
                    locId = insertLoc.LastInsertedId;
                }

                setClauses.Add("locid = @locid");
                cmd.Parameters.AddWithValue("@locid", locId);
            }

            // ── resolve locid from buildingId + roomId ──
            if (dto.BuildingId.HasValue && dto.RoomId.HasValue)
            {
                var locCmd = new MySqlCommand(
                    "SELECT id FROM loc WHERE buildingid = @bid AND roomid = @rid LIMIT 1",
                    connection, (MySqlTransaction)transaction);
                locCmd.Parameters.AddWithValue("@bid", dto.BuildingId.Value);
                locCmd.Parameters.AddWithValue("@rid", dto.RoomId.Value);

                var locId = await locCmd.ExecuteScalarAsync();

                if (locId == null)
                {
                    var insertLoc = new MySqlCommand(
                        "INSERT INTO loc (buildingid, roomid) VALUES (@bid, @rid)",
                        connection, (MySqlTransaction)transaction);
                    insertLoc.Parameters.AddWithValue("@bid", dto.BuildingId.Value);
                    insertLoc.Parameters.AddWithValue("@rid", dto.RoomId.Value);
                    await insertLoc.ExecuteNonQueryAsync();
                    locId = insertLoc.LastInsertedId;
                }

                setClauses.Add("locid = @locid");
                cmd.Parameters.AddWithValue("@locid", locId);
            }

            if (setClauses.Count == 0)
                return BadRequest("No fields to update");

            cmd.CommandText = $"UPDATE `{EscapeIdentifier(normalizedType)}` SET {string.Join(", ", setClauses)} WHERE id = @id";
            cmd.Parameters.AddWithValue("@id", id);

            var affected = await cmd.ExecuteNonQueryAsync();

            if (affected == 0)
            {
                await transaction.RollbackAsync();
                return NotFound("Item not found");
            }

            // ── if status is changing away from defect, remove defect_info row ──
            if (!string.IsNullOrEmpty(dto.Status) && dto.Status.ToLower() != "defect")
            {
                var deleteDefect = new MySqlCommand(
                    "DELETE FROM defective_info WHERE type = @type AND itemid = @itemid",
                    connection, (MySqlTransaction)transaction);
                deleteDefect.Parameters.AddWithValue("@type", normalizedType);
                deleteDefect.Parameters.AddWithValue("@itemid", id);
                await deleteDefect.ExecuteNonQueryAsync();
            }

            await LogActivity(connection, (MySqlTransaction)transaction,
                "UPDATE", $"{normalizedType.ToUpper()} ID {id} was updated");

            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, ex.Message);
        }

        return Ok(new { message = "Item updated successfully." });
    }

    // ─────────────────────────────
    // DEFECT INFO
    // ─────────────────────────────

    [HttpPost("defect-info")]
    public async Task<IActionResult> CreateDefectInfo([FromBody] DefectInfoDto dto)
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        using var cmd = new MySqlCommand(
            "INSERT INTO defective_info (date, text, type, itemid) VALUES (@date, @text, @type, @itemid)",
            connection);

        cmd.Parameters.AddWithValue("@date", dto.Date);
        cmd.Parameters.AddWithValue("@text", dto.Text);
        cmd.Parameters.AddWithValue("@type", dto.Type);
        cmd.Parameters.AddWithValue("@itemid", dto.ItemId);

        await cmd.ExecuteNonQueryAsync();

        return Ok(new { message = "Defect info saved." });
    }
}

// ─────────────────────────────
// DTO
// ─────────────────────────────

public class EditItemDto
{
    public string? Tag { get; set; }
    public string? Serial { get; set; }
    public string? Status { get; set; }
    public int? BuildingId { get; set; }
    public string? NewBuilding { get; set; }
    public int? RoomId { get; set; }
    public string? NewRoom { get; set; }
    public int? FromId { get; set; }
    public string? NewFrom { get; set; }
}

public class DefectInfoDto
{
    public DateTime Date { get; set; }
    public string? Text { get; set; }
    public string? Type { get; set; }
    public int ItemId { get; set; }
}