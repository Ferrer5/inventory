using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using MySqlConnector;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly string? _connStr;

    public InventoryController(AppDbContext context, IConfiguration configuration)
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

    [HttpPost("additem")]
    public async Task<IActionResult> AddItem([FromBody] AddItemDto dto)
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var newType = dto.Type.ToLower().Trim();

        // sanitize — only allow alphanumeric and underscores
        if (!System.Text.RegularExpressions.Regex.IsMatch(newType, @"^[a-z0-9_]+$"))
            return BadRequest("Invalid type name. Only letters, numbers, and underscores allowed.");

        // ── if type doesn't exist, create table + register in type_peri ─────
        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE LOWER(type) = @type", connection);

        typeCheck.Parameters.AddWithValue("@type", newType);

        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());

        if (exists == 0)
        {
            var createTable = new MySqlCommand($@"
                CREATE TABLE IF NOT EXISTS `{newType}` (
                    id        INT(11)      NOT NULL AUTO_INCREMENT,
                    tag       VARCHAR(255) NULL DEFAULT NULL,
                    status_id INT(11)      NULL DEFAULT NULL,
                    name      VARCHAR(255) NULL DEFAULT NULL,
                    locid     INT(11)      NULL DEFAULT NULL,
                    `from`    INT(11)      NULL DEFAULT NULL,
                    serialno  VARCHAR(255) NULL DEFAULT NULL,
                    PRIMARY KEY (id),
                    CONSTRAINT `fk_{newType}_status`
                        FOREIGN KEY (status_id) REFERENCES status(id),
                    CONSTRAINT `fk_{newType}_loc`
                        FOREIGN KEY (locid) REFERENCES loc(id),
                    CONSTRAINT `fk_{newType}_from`
                        FOREIGN KEY (`from`) REFERENCES `from`(id)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;", connection);

            await createTable.ExecuteNonQueryAsync();

            var insertType = new MySqlCommand(
                "INSERT INTO type_peri (type, display_name) VALUES (@type, @display)",
                connection);

            insertType.Parameters.AddWithValue("@type", newType);
            insertType.Parameters.AddWithValue("@display", dto.Type.Trim());

            await insertType.ExecuteNonQueryAsync();

            // LOG NEW TYPE
            await LogActivity(
                connection,
                "INSERT",
                $"New type created: {newType.ToUpper()}"
            );
        }

        // ── resolve status ──────────────────────────────────────────────────
        var statusCmd = new MySqlCommand(
            "SELECT id FROM status WHERE LOWER(status) = LOWER(@status)",
            connection);

        statusCmd.Parameters.AddWithValue("@status", dto.Status);

        var statusId = await statusCmd.ExecuteScalarAsync();

        if (statusId == null)
            return BadRequest("Invalid status");

        // ── resolve building ────────────────────────────────────────────────
        int? buildingId = dto.BuildingId;

        if (buildingId == null && !string.IsNullOrWhiteSpace(dto.NewBuilding))
        {
            var buildingCmd = new MySqlCommand(
                "INSERT INTO building (name) VALUES (@name); SELECT LAST_INSERT_ID();",
                connection);

            buildingCmd.Parameters.AddWithValue("@name", dto.NewBuilding.Trim());

            buildingId = Convert.ToInt32(await buildingCmd.ExecuteScalarAsync());

            await LogActivity(
                connection,
                "INSERT",
                $"Building added: {dto.NewBuilding}"
            );
        }

        // ── resolve room ────────────────────────────────────────────────────
        int? roomId = dto.RoomId;

        if (roomId == null && !string.IsNullOrWhiteSpace(dto.NewRoom))
        {
            var roomCmd = new MySqlCommand(
                "INSERT INTO room (name) VALUES (@name); SELECT LAST_INSERT_ID();",
                connection);

            roomCmd.Parameters.AddWithValue("@name", dto.NewRoom.Trim());

            roomId = Convert.ToInt32(await roomCmd.ExecuteScalarAsync());

            await LogActivity(
                connection,
                "INSERT",
                $"Room added: {dto.NewRoom}"
            );
        }

        // ── resolve loc ─────────────────────────────────────────────────────
        int? locId = null;

        if (buildingId.HasValue && roomId.HasValue)
        {
            var locCheck = new MySqlCommand(
                "SELECT id FROM loc WHERE buildingid = @b AND roomid = @r LIMIT 1",
                connection);

            locCheck.Parameters.AddWithValue("@b", buildingId.Value);
            locCheck.Parameters.AddWithValue("@r", roomId.Value);

            var existingLoc = await locCheck.ExecuteScalarAsync();

            if (existingLoc != null)
            {
                locId = Convert.ToInt32(existingLoc);
            }
            else
            {
                var locCmd = new MySqlCommand(
                    "INSERT INTO loc (buildingid, roomid) VALUES (@b, @r); SELECT LAST_INSERT_ID();",
                    connection);

                locCmd.Parameters.AddWithValue("@b", buildingId.Value);
                locCmd.Parameters.AddWithValue("@r", roomId.Value);

                locId = Convert.ToInt32(await locCmd.ExecuteScalarAsync());
            }
        }

        // ── resolve from ────────────────────────────────────────────────────
        int? fromId = dto.FromId;

        if (fromId == null && !string.IsNullOrWhiteSpace(dto.NewFrom))
        {
            var newFromCmd = new MySqlCommand(
                "INSERT INTO `from` (source) VALUES (@source); SELECT LAST_INSERT_ID();",
                connection);

            newFromCmd.Parameters.AddWithValue("@source", dto.NewFrom.Trim());

            fromId = Convert.ToInt32(await newFromCmd.ExecuteScalarAsync());

            await LogActivity(
                connection,
                "INSERT",
                $"New source added: {dto.NewFrom}"
            );
        }

        // ── insert item ─────────────────────────────────────────────────────
        var insertCmd = new MySqlCommand($@"
            INSERT INTO `{newType}` (tag, serialno, status_id, `from`, locid)
            VALUES (@tag, @serial, @statusId, @fromId, @locId)",
            connection);

        insertCmd.Parameters.AddWithValue("@tag", dto.Tag);
        insertCmd.Parameters.AddWithValue("@serial",
            string.IsNullOrEmpty(dto.Serial)
                ? DBNull.Value
                : dto.Serial);

        insertCmd.Parameters.AddWithValue("@statusId", statusId);

        insertCmd.Parameters.AddWithValue("@fromId",
            fromId.HasValue
                ? fromId.Value
                : DBNull.Value);

        insertCmd.Parameters.AddWithValue("@locId",
            locId.HasValue
                ? locId.Value
                : DBNull.Value);

        await insertCmd.ExecuteNonQueryAsync();

        // ─────────────────────────────
        // LOG ITEM INSERT
        // ─────────────────────────────
        await LogActivity(
            connection,
            "INSERT",
            $"{newType.ToUpper()} item added (Tag: {dto.Tag})"
        );

        return Ok(new
        {
            message = "Item added successfully."
        });
    }
}

public class AddItemDto
{
    public string Type { get; set; } = "";
    public string Tag { get; set; } = "";
    public string? Serial { get; set; }
    public string Status { get; set; } = "";
    public int? FromId { get; set; }
    public int? BuildingId { get; set; }
    public string? NewBuilding { get; set; }
    public int? RoomId { get; set; }
    public string? NewRoom { get; set; }
    public string? NewType { get; set; }
    public string? NewFrom { get; set; }
}