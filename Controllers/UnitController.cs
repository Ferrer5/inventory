using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using inventoryweb.Data;
using inventoryweb.Models;
using MySqlConnector;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UnitController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly string? _connStr;

    public UnitController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string EscapeIdentifier(string value) => value.Replace("`", "``");

    // Gets all ACTIVE categories from type_peri (iscoretype = 1 only).
    // These are the categories that appear as columns on the Unit page
    // and in the Register panel. iscoretype = 0 categories are inventory-only.
    private async Task<List<(string type, string displayName)>> GetCategoriesAsync(
        MySqlConnection conn, MySqlTransaction? tx = null)
    {
        var categories = new List<(string type, string displayName)>();
        var sql = @"SELECT type, COALESCE(display_name, type)
                    FROM type_peri
                    WHERE type IS NOT NULL AND iscoretype = 1
                    ORDER BY id";
        using var cmd = tx != null
            ? new MySqlCommand(sql, conn, tx)
            : new MySqlCommand(sql, conn);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            categories.Add((reader.GetString(0), reader.GetString(1)));
        return categories;
    }

    // Gets the slot column name on units for a given category type
    private static string SlotColumn(string type) => $"{type}_id";

    // Gets the mapping table name for a given category type
    private static string MappingTable(string type) => $"u{type}";

    // Gets all items assigned to a unit slot via the mapping table
    private async Task<List<(int mappingId, int itemId, string tag, string status)>> GetMappedItems(
        MySqlConnection conn,
        string type,
        int slotValue)
    {
        var result = new List<(int, int, string, string)>();
        var mappingTable = MappingTable(type);
        var itemTable    = EscapeIdentifier(type);

        var sql = $@"
            SELECT m.id, m.item_id, i.tag, COALESCE(s.status, '') AS status
            FROM `{EscapeIdentifier(mappingTable)}` m
            JOIN `{itemTable}` i ON m.item_id = i.id
            LEFT JOIN status s ON i.status_id = s.id
            WHERE m.record_id = @slotValue";

        using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@slotValue", slotValue);

        try
        {
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add((
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.GetString(2),
                    reader.GetString(3)
                ));
            }
        }
        catch { /* mapping table may not exist yet for dynamic future categories */ }

        return result;
    }

    // Sets item status directly on the item's table
    private async Task SetItemStatusRaw(MySqlConnection conn, string type, int itemId, int statusId,
        MySqlTransaction? tx = null)
    {
        var sql = $"UPDATE `{EscapeIdentifier(type)}` SET status_id = @statusId WHERE id = @id";
        using var cmd = tx != null
            ? new MySqlCommand(sql, conn, tx)
            : new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@statusId", statusId);
        cmd.Parameters.AddWithValue("@id", itemId);
        await cmd.ExecuteNonQueryAsync();
    }

    // Gets the slot value (units.{type}_id) for a given unit
    private async Task<int?> GetSlotValue(MySqlConnection conn, int unitId, string type,
        MySqlTransaction? tx = null)
    {
        var col = EscapeIdentifier(SlotColumn(type));
        var sql = $"SELECT `{col}` FROM units WHERE id = @unitId";
        using var cmd = tx != null
            ? new MySqlCommand(sql, conn, tx)
            : new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@unitId", unitId);
        var val = await cmd.ExecuteScalarAsync();
        if (val == null || val == DBNull.Value) return null;
        return Convert.ToInt32(val);
    }

    // Sets or clears the slot column on units
    private async Task SetSlotValue(MySqlConnection conn, int unitId, string type, int? value,
        MySqlTransaction? tx = null)
    {
        var col = EscapeIdentifier(SlotColumn(type));
        var sql = $"UPDATE units SET `{col}` = @value WHERE id = @unitId";
        using var cmd = tx != null
            ? new MySqlCommand(sql, conn, tx)
            : new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@value", value.HasValue ? value.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("@unitId", unitId);
        await cmd.ExecuteNonQueryAsync();
    }

    // ── GET /api/unit/list ────────────────────────────────────────────────────
    [HttpGet("list")]
    public async Task<IActionResult> GetUnits()
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        var categories = await GetCategoriesAsync(conn);

        using var unitCmd = new MySqlCommand(@"
            SELECT u.id, u.tag, u.status_id,
                   COALESCE(s.status, '') AS status,
                   COALESCE(r.name, '')  AS room,
                   COALESCE(b.name, '')  AS building,
                   u.locid
            FROM units u
            LEFT JOIN status s   ON u.status_id   = s.id
            LEFT JOIN loc l      ON u.locid        = l.id
            LEFT JOIN room r     ON l.roomid       = r.id
            LEFT JOIN building b ON l.buildingid   = b.id
            ORDER BY u.id", conn);

        var unitRows = new List<(int id, string tag, string status, string room, string building, int? locid)>();
        using (var reader = await unitCmd.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                unitRows.Add((
                    reader.GetInt32(0),
                    reader.IsDBNull(1) ? "" : reader.GetString(1),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.IsDBNull(6) ? null : reader.GetInt32(6)
                ));
            }
        }

        var result = new List<object>();

        foreach (var u in unitRows)
        {
            var slotCols = categories.Select(c => $"`{EscapeIdentifier(SlotColumn(c.type))}`");
            var slotSql  = $"SELECT {string.Join(", ", slotCols)} FROM units WHERE id = @id";

            using var slotCmd = new MySqlCommand(slotSql, conn);
            slotCmd.Parameters.AddWithValue("@id", u.id);

            var slotValues = new Dictionary<string, int?>();
            using (var reader = await slotCmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    for (int i = 0; i < categories.Count; i++)
                    {
                        slotValues[categories[i].type] = reader.IsDBNull(i)
                            ? null
                            : reader.GetInt32(i);
                    }
                }
            }

            var categoryItems = new Dictionary<string, List<object>>();
            foreach (var (type, displayName) in categories)
            {
                var slotVal = slotValues.GetValueOrDefault(type);
                if (slotVal.HasValue)
                {
                    var items = await GetMappedItems(conn, type, slotVal.Value);
                    categoryItems[type] = items.Select(i => (object)new
                    {
                        mappingId = i.mappingId,
                        itemId    = i.itemId,
                        tag       = i.tag,
                        status    = i.status,
                    }).ToList();
                }
                else
                {
                    categoryItems[type] = new List<object>();
                }
            }

            result.Add(new
            {
                id         = u.id,
                tag        = u.tag,
                status     = u.status,
                room       = u.room,
                building   = u.building,
                locid      = u.locid,
                slotValues,
                categories = categoryItems,
            });
        }

        return Ok(new
        {
            categoryMeta = categories.Select(c => new { type = c.type, displayName = c.displayName }),
            units        = result
        });
    }

    // ── POST /api/unit/assignitem ─────────────────────────────────────────────
    [HttpPost("assignitem")]
    public async Task<IActionResult> AssignItem([FromBody] AssignDto dto)
    {
        var type = dto.Column.ToLower();

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        try
        {
            using var typeCheck = new MySqlCommand(
                "SELECT COUNT(*) FROM type_peri WHERE type = @type", conn, tx);
            typeCheck.Parameters.AddWithValue("@type", type);
            if (Convert.ToInt32(await typeCheck.ExecuteScalarAsync()) == 0)
                return BadRequest("Unknown category type");

            var slotVal = await GetSlotValue(conn, dto.UnitId, type, tx);

            if (!slotVal.HasValue)
            {
                await SetSlotValue(conn, dto.UnitId, type, dto.ItemId, tx);
                slotVal = dto.ItemId;
            }

            var mappingTable = EscapeIdentifier(MappingTable(type));
            using var insertCmd = new MySqlCommand(
                $"INSERT INTO `{mappingTable}` (record_id, item_id) VALUES (@recordId, @itemId)",
                conn, tx);
            insertCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
            insertCmd.Parameters.AddWithValue("@itemId", dto.ItemId);
            await insertCmd.ExecuteNonQueryAsync();

            await SetItemStatusRaw(conn, type, dto.ItemId, 1, tx);

            await tx.CommitAsync();
            return Ok();
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, ex.Message);
        }
    }

    // ── POST /api/unit/pullout ────────────────────────────────────────────────
    [HttpPost("pullout")]
    public async Task<IActionResult> PullOut([FromBody] PullOutDto dto)
    {
        var type = dto.Column.ToLower();

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        try
        {
            var slotVal = await GetSlotValue(conn, dto.UnitId, type, tx);
            if (!slotVal.HasValue)
                return BadRequest("No slot assigned for this category");

            var mappingTable = EscapeIdentifier(MappingTable(type));

            using var deleteCmd = new MySqlCommand(
                $"DELETE FROM `{mappingTable}` WHERE record_id = @recordId AND item_id = @itemId",
                conn, tx);
            deleteCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
            deleteCmd.Parameters.AddWithValue("@itemId", dto.ItemId);
            await deleteCmd.ExecuteNonQueryAsync();

            await SetItemStatusRaw(conn, type, dto.ItemId, 2, tx);

            using var countCmd = new MySqlCommand(
                $"SELECT COUNT(*) FROM `{mappingTable}` WHERE record_id = @recordId",
                conn, tx);
            countCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
            var remaining = Convert.ToInt32(await countCmd.ExecuteScalarAsync());

            if (remaining == 0)
                await SetSlotValue(conn, dto.UnitId, type, null, tx);

            await tx.CommitAsync();
            return Ok();
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, ex.Message);
        }
    }

    // ── POST /api/unit/replaceitem ────────────────────────────────────────────
    [HttpPost("replaceitem")]
    public async Task<IActionResult> ReplaceItem([FromBody] ReplaceDto dto)
    {
        var type = dto.Column.ToLower();

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        try
        {
            var slotVal = await GetSlotValue(conn, dto.UnitId, type, tx);
            if (!slotVal.HasValue)
                return BadRequest("No slot assigned for this category");

            var mappingTable = EscapeIdentifier(MappingTable(type));

            if (dto.OldItemId.HasValue)
            {
                using var deleteCmd = new MySqlCommand(
                    $"DELETE FROM `{mappingTable}` WHERE record_id = @recordId AND item_id = @itemId",
                    conn, tx);
                deleteCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
                deleteCmd.Parameters.AddWithValue("@itemId", dto.OldItemId.Value);
                await deleteCmd.ExecuteNonQueryAsync();

                await SetItemStatusRaw(conn, type, dto.OldItemId.Value, 2, tx);
            }

            using var insertCmd = new MySqlCommand(
                $"INSERT INTO `{mappingTable}` (record_id, item_id) VALUES (@recordId, @itemId)",
                conn, tx);
            insertCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
            insertCmd.Parameters.AddWithValue("@itemId", dto.NewItemId);
            await insertCmd.ExecuteNonQueryAsync();

            await SetItemStatusRaw(conn, type, dto.NewItemId, 1, tx);

            await tx.CommitAsync();
            return Ok();
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, ex.Message);
        }
    }

    // ── DELETE /api/unit/delete/{id} ──────────────────────────────────────────
    [HttpDelete("delete/{id}")]
    public async Task<IActionResult> DeleteUnit(int id)
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        // Need the database name for information_schema lookups
        string dbName;
        using (var dbCmd = new MySqlCommand("SELECT DATABASE()", conn))
            dbName = (string)(await dbCmd.ExecuteScalarAsync())!;

        using var tx = await conn.BeginTransactionAsync();

        try
        {
            // ── 1. Pull out all assigned items across every active category ────
            var categories = await GetCategoriesAsync(conn, tx);

            foreach (var (type, _) in categories)
            {
                var slotVal = await GetSlotValue(conn, id, type, tx);
                if (!slotVal.HasValue) continue;

                var mappingTable = EscapeIdentifier(MappingTable(type));

                using var itemsCmd = new MySqlCommand(
                    $"SELECT item_id FROM `{mappingTable}` WHERE record_id = @recordId",
                    conn, tx);
                itemsCmd.Parameters.AddWithValue("@recordId", slotVal.Value);

                var itemIds = new List<int>();
                using (var reader = await itemsCmd.ExecuteReaderAsync())
                    while (await reader.ReadAsync())
                        itemIds.Add(reader.GetInt32(0));

                foreach (var itemId in itemIds)
                {
                    // Check current status — keep defect items as defect (status_id = 3)
                    using var statusCheck = new MySqlCommand(
                        $"SELECT status_id FROM `{EscapeIdentifier(type)}` WHERE id = @id",
                        conn, tx);
                    statusCheck.Parameters.AddWithValue("@id", itemId);
                    var currentStatus = Convert.ToInt32(await statusCheck.ExecuteScalarAsync());
                    if (currentStatus != 3)
                        await SetItemStatusRaw(conn, type, itemId, 2, tx);
                }

                using var deleteMapping = new MySqlCommand(
                    $"DELETE FROM `{mappingTable}` WHERE record_id = @recordId",
                    conn, tx);
                deleteMapping.Parameters.AddWithValue("@recordId", slotVal.Value);
                await deleteMapping.ExecuteNonQueryAsync();
            }

            // ── 2. Grab the locid before deleting the unit row ────────────────
            using var locCmd = new MySqlCommand(
                "SELECT locid FROM units WHERE id = @id", conn, tx);
            locCmd.Parameters.AddWithValue("@id", id);
            var locIdVal = await locCmd.ExecuteScalarAsync();
            int? locId = (locIdVal == null || locIdVal == DBNull.Value)
                ? null : Convert.ToInt32(locIdVal);

            // ── 3. Delete the unit row ─────────────────────────────────────────
            using var deleteUnit = new MySqlCommand(
                "DELETE FROM units WHERE id = @id", conn, tx);
            deleteUnit.Parameters.AddWithValue("@id", id);
            await deleteUnit.ExecuteNonQueryAsync();

            // ── 4. Clean up the loc row ───────────────────────────────────────
            // Find every table that has a FK referencing loc(id) dynamically so
            // we never miss a table (e.g. tv, sysunit, avr, monitor, etc.) and
            // null their locid before deleting the loc row.
            if (locId.HasValue)
            {
                // Query information_schema for all tables that FK-reference loc(id)
                var refTables = new List<(string tableName, string columnName)>();
                using (var fkCmd = new MySqlCommand(@"
                    SELECT TABLE_NAME, COLUMN_NAME
                    FROM information_schema.KEY_COLUMN_USAGE
                    WHERE TABLE_SCHEMA          = @db
                      AND REFERENCED_TABLE_NAME = 'loc'
                      AND REFERENCED_COLUMN_NAME = 'id'", conn, tx))
                {
                    fkCmd.Parameters.AddWithValue("@db", dbName);
                    using var reader = await fkCmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                        refTables.Add((reader.GetString(0), reader.GetString(1)));
                }

                // Null out locid on every referencing table
                foreach (var (tbl, col) in refTables)
                {
                    using var nullCmd = new MySqlCommand(
                        $"UPDATE `{EscapeIdentifier(tbl)}` SET `{EscapeIdentifier(col)}` = NULL WHERE `{EscapeIdentifier(col)}` = @locId",
                        conn, tx);
                    nullCmd.Parameters.AddWithValue("@locId", locId.Value);
                    await nullCmd.ExecuteNonQueryAsync();
                }

                // Now safe to delete the loc row
                using var deleteLoc = new MySqlCommand(
                    "DELETE FROM loc WHERE id = @id", conn, tx);
                deleteLoc.Parameters.AddWithValue("@id", locId.Value);
                await deleteLoc.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return Ok();
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, ex.Message);
        }
    }

    // ── POST /api/unit/update ─────────────────────────────────────────────────
    [HttpPost("update")]
    public async Task<IActionResult> UpdateUnit([FromBody] UpdateDto dto)
    {
        var unit = await _context.Units.FindAsync(dto.UnitId);
        if (unit == null) return BadRequest("Unit not found");

        if (dto.Column.ToLower() == "status")
        {
            var status = await _context.Statuses
                .FirstOrDefaultAsync(s => s.Status1 != null &&
                                          s.Status1.ToLower() == dto.Value.ToLower());
            if (status == null) return BadRequest("Status not found");
            unit.StatusId = status.Id;
        }

        await _context.SaveChangesAsync();
        return Ok();
    }

    // ── POST /api/unit/updatetag ──────────────────────────────────────────────
    [HttpPost("updatetag")]
    public async Task<IActionResult> UpdateTag([FromBody] UpdateTagDto dto)
    {
        var unit = await _context.Units.FindAsync(dto.UnitId);
        if (unit == null) return BadRequest("Unit not found");
        unit.Tag = dto.Tag;
        await _context.SaveChangesAsync();
        return Ok();
    }

    // ── POST /api/unit/updatelocation ─────────────────────────────────────────
    [HttpPost("updatelocation")]
    public async Task<IActionResult> UpdateLocation([FromBody] UpdateLocationDto dto)
    {
        var unit = await _context.Units
            .Include(u => u.Loc)
            .FirstOrDefaultAsync(u => u.Id == dto.UnitId);
        if (unit == null) return BadRequest("Unit not found");

        int buildingId = unit.Loc?.Buildingid ?? 6;
        int roomId     = unit.Loc?.Roomid     ?? 11;

        if (dto.Column.ToLower() == "building")
        {
            if (dto.ExistingId.HasValue)
                buildingId = dto.ExistingId.Value;
            else if (!string.IsNullOrWhiteSpace(dto.NewName))
            {
                var b = new Building { Name = dto.NewName.Trim() };
                _context.Buildings.Add(b);
                await _context.SaveChangesAsync();
                buildingId = b.Id;
            }
        }
        else if (dto.Column.ToLower() == "room")
        {
            if (dto.ExistingId.HasValue)
                roomId = dto.ExistingId.Value;
            else if (!string.IsNullOrWhiteSpace(dto.NewName))
            {
                var r = new Room { Name = dto.NewName.Trim() };
                _context.Rooms.Add(r);
                await _context.SaveChangesAsync();
                roomId = r.Id;
            }
        }

        var loc = await _context.Locs
            .FirstOrDefaultAsync(l => l.Buildingid == buildingId && l.Roomid == roomId);
        if (loc == null)
        {
            loc = new Loc { Buildingid = buildingId, Roomid = roomId };
            _context.Locs.Add(loc);
            await _context.SaveChangesAsync();
        }

        unit.Locid = loc.Id;
        await _context.SaveChangesAsync();
        return Ok();
    }

    // ── POST /api/unit/register ───────────────────────────────────────────────
    // Creates a new unit row. Tag auto-fills to zero-padded id if not provided.
    // No items assigned yet — use assignitem after.
    [HttpPost("register")]
    public async Task<IActionResult> RegisterUnit([FromBody] RegisterUnitDto dto)
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        try
        {
            // ── Resolve building ──────────────────────────────────────────────
            int? buildingId = dto.BuildingId;

            if (!buildingId.HasValue && !string.IsNullOrWhiteSpace(dto.NewBuilding))
            {
                using var existCheck = new MySqlCommand(
                    "SELECT id FROM building WHERE LOWER(name) = LOWER(@name) LIMIT 1",
                    conn, tx);
                existCheck.Parameters.AddWithValue("@name", dto.NewBuilding.Trim());
                var existing = await existCheck.ExecuteScalarAsync();

                if (existing != null)
                    buildingId = Convert.ToInt32(existing);
                else
                {
                    using var insertBuilding = new MySqlCommand(
                        "INSERT INTO building (name) VALUES (@name)", conn, tx);
                    insertBuilding.Parameters.AddWithValue("@name", dto.NewBuilding.Trim());
                    await insertBuilding.ExecuteNonQueryAsync();
                    buildingId = (int)insertBuilding.LastInsertedId;
                }
            }

            // ── Resolve room ──────────────────────────────────────────────────
            int? roomId = dto.RoomId;

            if (!roomId.HasValue && !string.IsNullOrWhiteSpace(dto.NewRoom))
            {
                using var existCheck = new MySqlCommand(
                    "SELECT id FROM room WHERE LOWER(name) = LOWER(@name) LIMIT 1",
                    conn, tx);
                existCheck.Parameters.AddWithValue("@name", dto.NewRoom.Trim());
                var existing = await existCheck.ExecuteScalarAsync();

                if (existing != null)
                    roomId = Convert.ToInt32(existing);
                else
                {
                    using var insertRoom = new MySqlCommand(
                        "INSERT INTO room (name) VALUES (@name)", conn, tx);
                    insertRoom.Parameters.AddWithValue("@name", dto.NewRoom.Trim());
                    await insertRoom.ExecuteNonQueryAsync();
                    roomId = (int)insertRoom.LastInsertedId;
                }
            }

            // ── Resolve or create loc ─────────────────────────────────────────
            int? locId = null;
            if (buildingId.HasValue && roomId.HasValue)
            {
                using var locCmd = new MySqlCommand(
                    "SELECT id FROM loc WHERE buildingid = @bid AND roomid = @rid LIMIT 1",
                    conn, tx);
                locCmd.Parameters.AddWithValue("@bid", buildingId.Value);
                locCmd.Parameters.AddWithValue("@rid", roomId.Value);
                var existingLoc = await locCmd.ExecuteScalarAsync();

                if (existingLoc != null)
                    locId = Convert.ToInt32(existingLoc);
                else
                {
                    using var insertLoc = new MySqlCommand(
                        "INSERT INTO loc (buildingid, roomid) VALUES (@bid, @rid)",
                        conn, tx);
                    insertLoc.Parameters.AddWithValue("@bid", buildingId.Value);
                    insertLoc.Parameters.AddWithValue("@rid", roomId.Value);
                    await insertLoc.ExecuteNonQueryAsync();
                    locId = (int)insertLoc.LastInsertedId;
                }
            }

            // ── Insert unit (tag = null first, fill after we have the id) ─────
            using var insertUnit = new MySqlCommand(
                "INSERT INTO units (tag, status_id, locid) VALUES (@tag, 2, @locid)",
                conn, tx);
            insertUnit.Parameters.AddWithValue("@tag",
                string.IsNullOrWhiteSpace(dto.Tag) ? DBNull.Value : dto.Tag.Trim());
            insertUnit.Parameters.AddWithValue("@locid",
                locId.HasValue ? locId.Value : DBNull.Value);
            await insertUnit.ExecuteNonQueryAsync();

            var newUnitId = (int)insertUnit.LastInsertedId;

            // ── Auto-fill tag with zero-padded id if no tag was provided ──────
            if (string.IsNullOrWhiteSpace(dto.Tag))
            {
                var autoTag = newUnitId.ToString("D3"); // e.g. 1 → "001"
                using var updateTag = new MySqlCommand(
                    "UPDATE units SET tag = @tag WHERE id = @id", conn, tx);
                updateTag.Parameters.AddWithValue("@tag", autoTag);
                updateTag.Parameters.AddWithValue("@id",  newUnitId);
                await updateTag.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return Ok(new { unitId = newUnitId });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return StatusCode(500, ex.Message);
        }
    }

    // ── GET /api/unit/categories ──────────────────────────────────────────────
    // Returns ALL type_peri entries with their iscoretype flag.
    // Used by the Manage Categories panel to show all available types.
    [HttpGet("categories")]
    public async Task<IActionResult> GetAllCategories()
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        var categories = new List<object>();
        using var cmd = new MySqlCommand(
            "SELECT id, type, COALESCE(display_name, type) AS display_name, iscoretype FROM type_peri WHERE type IS NOT NULL ORDER BY display_name",
            conn);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            categories.Add(new
            {
                id          = reader.GetInt32(0),
                type        = reader.GetString(1),
                displayName = reader.GetString(2),
                isCoreType  = reader.GetInt32(3) == 1,
            });
        }

        return Ok(categories);
    }

    // ── GET /api/unit/toggleprecheck/{type} ───────────────────────────────────
    // Called BEFORE the user confirms toggle OFF.
    // Returns how many items are currently assigned so the warning dialog
    // can show a meaningful count without any side effects.
    [HttpGet("toggleprecheck/{type}")]
    public async Task<IActionResult> TogglePrecheck(string type)
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        string dbName;
        using (var dbCmd = new MySqlCommand("SELECT DATABASE()", conn))
            dbName = (string)(await dbCmd.ExecuteScalarAsync())!;

        bool mappingExists = await TableExists(conn, null, dbName, MappingTable(type));
        if (!mappingExists)
            return Ok(new { assignedItems = 0 });

        var mappingTable = EscapeIdentifier(MappingTable(type));
        using var countCmd = new MySqlCommand(
            $"SELECT COUNT(DISTINCT item_id) FROM `{mappingTable}`", conn);
        var count = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
        return Ok(new { assignedItems = count });
    }

    // ── POST /api/unit/togglecategory ─────────────────────────────────────────
    // Toggle OFF (isCore = false):
    //   1. Set all items in u{type} to inactive (status_id = 2)
    //   2. Drop FK constraints on u{type} (looked up dynamically via information_schema)
    //   3. DROP TABLE u{type}
    //   4. Drop FK constraint on units.{type}_id, then DROP COLUMN
    //   5. Set iscoretype = 0
    //
    // Toggle ON (isCore = true):
    //   1. ADD COLUMN units.{type}_id INT NULL UNIQUE
    //   2. CREATE TABLE u{type} (id, record_id, item_id)
    //   3. ADD FK u{type}.item_id → {type}(id)
    //   4. ADD FK u{type}.record_id → units({type}_id)
    //   5. Set iscoretype = 1
    [HttpPost("togglecategory")]
    public async Task<IActionResult> ToggleCategory([FromBody] ToggleCategoryDto dto)
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        // ── Validate type exists ───────────────────────────────────────────────
        using (var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE type = @type", conn))
        {
            typeCheck.Parameters.AddWithValue("@type", dto.Type);
            if (Convert.ToInt32(await typeCheck.ExecuteScalarAsync()) == 0)
                return BadRequest("Unknown type");
        }

        var safeType     = EscapeIdentifier(dto.Type);
        var mappingTable = EscapeIdentifier(MappingTable(dto.Type));
        var slotCol      = EscapeIdentifier(SlotColumn(dto.Type));

        // ── Need database name for information_schema lookups ──────────────────
        string dbName;
        using (var dbCmd = new MySqlCommand("SELECT DATABASE()", conn))
            dbName = (string)(await dbCmd.ExecuteScalarAsync())!;

        // NOTE: DDL statements (ALTER TABLE, DROP TABLE, CREATE TABLE) auto-commit
        // in MySQL InnoDB and cannot be rolled back. The transaction below covers
        // only the DML steps (status updates, iscoretype flip). The DDL steps run
        // on the bare connection before the transaction is opened.

        if (!dto.IsCore)
        {
            // ── TOGGLE OFF ─────────────────────────────────────────────────────

            bool mappingExists = await TableExists(conn, null, dbName, MappingTable(dto.Type));

            // 1. Collect item_ids and set them inactive (DML — do inside tx)
            var itemIds = new List<int>();

            if (mappingExists)
            {
                using var itemsCmd = new MySqlCommand(
                    $"SELECT DISTINCT item_id FROM `{mappingTable}`", conn);
                using var reader = await itemsCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                    itemIds.Add(reader.GetInt32(0));
            }

            // Open tx for DML only
            using var tx = await conn.BeginTransactionAsync();
            try
            {
                foreach (var itemId in itemIds)
                    await SetItemStatusRaw(conn, dto.Type, itemId, 2, tx);

                // Flip iscoretype inside the same tx
                using var updateOff = new MySqlCommand(
                    "UPDATE type_peri SET iscoretype = 0 WHERE type = @type", conn, tx);
                updateOff.Parameters.AddWithValue("@type", dto.Type);
                await updateOff.ExecuteNonQueryAsync();

                await tx.CommitAsync();
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, ex.Message);
            }

            // 2–4. DDL — runs outside any transaction (auto-commits in MySQL)
            try
            {
                if (mappingExists)
                {
                    // Drop FKs on u{type}
                    var fkNames = await GetForeignKeyNames(conn, null, dbName, MappingTable(dto.Type));
                    foreach (var fk in fkNames)
                    {
                        using var dropFk = new MySqlCommand(
                            $"ALTER TABLE `{mappingTable}` DROP FOREIGN KEY `{EscapeIdentifier(fk)}`",
                            conn);
                        await dropFk.ExecuteNonQueryAsync();
                    }

                    // Drop the mapping table
                    using var dropTable = new MySqlCommand(
                        $"DROP TABLE `{mappingTable}`", conn);
                    await dropTable.ExecuteNonQueryAsync();
                }

                // Drop FK on units.{type}_id then drop the column
                bool slotColExists = await ColumnExists(conn, null, dbName, "units", SlotColumn(dto.Type));
                if (slotColExists)
                {
                    var unitsFkNames = await GetForeignKeyNamesForColumn(
                        conn, null, dbName, "units", SlotColumn(dto.Type));
                    foreach (var fk in unitsFkNames)
                    {
                        using var dropFk = new MySqlCommand(
                            $"ALTER TABLE `units` DROP FOREIGN KEY `{EscapeIdentifier(fk)}`",
                            conn);
                        await dropFk.ExecuteNonQueryAsync();
                    }

                    using var dropCol = new MySqlCommand(
                        $"ALTER TABLE `units` DROP COLUMN `{slotCol}`", conn);
                    await dropCol.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"DDL error during toggle OFF: {ex.Message}");
            }

            return Ok(new { type = dto.Type, isCoreType = false, affectedItems = itemIds.Count });
        }
        else
        {
            // ── TOGGLE ON ──────────────────────────────────────────────────────

            // All DDL — runs outside any transaction
            try
            {
                // 1. Add units.{type}_id INT NULL UNIQUE if missing
                bool slotColExists = await ColumnExists(conn, null, dbName, "units", SlotColumn(dto.Type));
                if (!slotColExists)
                {
                    using var addCol = new MySqlCommand(
                        $"ALTER TABLE `units` ADD COLUMN `{slotCol}` INT NULL, ADD UNIQUE(`{slotCol}`)",
                        conn);
                    await addCol.ExecuteNonQueryAsync();
                }

                // 2. Create u{type} mapping table if missing
                bool mappingExists = await TableExists(conn, null, dbName, MappingTable(dto.Type));
                if (!mappingExists)
                {
                    using var createTable = new MySqlCommand($@"
                        CREATE TABLE `{mappingTable}` (
                            id        INT NOT NULL AUTO_INCREMENT,
                            record_id INT NULL,
                            item_id   INT NULL,
                            PRIMARY KEY (id)
                        )", conn);
                    await createTable.ExecuteNonQueryAsync();

                    // 3. FK: u{type}.item_id → {type}(id)
                    using var fk1 = new MySqlCommand($@"
                        ALTER TABLE `{mappingTable}`
                            ADD CONSTRAINT `{mappingTable}_ibfk_item`
                            FOREIGN KEY (item_id) REFERENCES `{safeType}`(id)",
                        conn);
                    await fk1.ExecuteNonQueryAsync();

                    // 4. FK: u{type}.record_id → units({type}_id)
                    using var fk2 = new MySqlCommand($@"
                        ALTER TABLE `{mappingTable}`
                            ADD CONSTRAINT `{mappingTable}_ibfk_record`
                            FOREIGN KEY (record_id) REFERENCES `units`(`{slotCol}`)",
                        conn);
                    await fk2.ExecuteNonQueryAsync();
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"DDL error during toggle ON: {ex.Message}");
            }

            // Flip iscoretype (DML — use a small tx)
            using var tx = await conn.BeginTransactionAsync();
            try
            {
                using var updateOn = new MySqlCommand(
                    "UPDATE type_peri SET iscoretype = 1 WHERE type = @type", conn, tx);
                updateOn.Parameters.AddWithValue("@type", dto.Type);
                await updateOn.ExecuteNonQueryAsync();
                await tx.CommitAsync();
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return StatusCode(500, ex.Message);
            }

            return Ok(new { type = dto.Type, isCoreType = true, affectedItems = 0 });
        }
    }

    // ── Schema helpers ─────────────────────────────────────────────────────────

    private static async Task<bool> TableExists(
        MySqlConnection conn, MySqlTransaction? tx, string dbName, string tableName)
    {
        const string sql = @"SELECT COUNT(*) FROM information_schema.TABLES
                             WHERE TABLE_SCHEMA = @db AND TABLE_NAME = @tbl";
        using var cmd = tx != null
            ? new MySqlCommand(sql, conn, tx)
            : new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@db",  dbName);
        cmd.Parameters.AddWithValue("@tbl", tableName);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    private static async Task<bool> ColumnExists(
        MySqlConnection conn, MySqlTransaction? tx, string dbName, string tableName, string columnName)
    {
        const string sql = @"SELECT COUNT(*) FROM information_schema.COLUMNS
                             WHERE TABLE_SCHEMA = @db AND TABLE_NAME = @tbl AND COLUMN_NAME = @col";
        using var cmd = tx != null
            ? new MySqlCommand(sql, conn, tx)
            : new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@db",  dbName);
        cmd.Parameters.AddWithValue("@tbl", tableName);
        cmd.Parameters.AddWithValue("@col", columnName);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    // Returns all FK constraint names on a given table
    private static async Task<List<string>> GetForeignKeyNames(
        MySqlConnection conn, MySqlTransaction? tx, string dbName, string tableName)
    {
        var names = new List<string>();
        const string sql = @"SELECT DISTINCT CONSTRAINT_NAME
                             FROM information_schema.KEY_COLUMN_USAGE
                             WHERE TABLE_SCHEMA = @db
                               AND TABLE_NAME   = @tbl
                               AND REFERENCED_TABLE_NAME IS NOT NULL";
        using var cmd = tx != null
            ? new MySqlCommand(sql, conn, tx)
            : new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@db",  dbName);
        cmd.Parameters.AddWithValue("@tbl", tableName);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            names.Add(reader.GetString(0));
        return names;
    }

    // Returns FK constraint names that reference a specific column on a table
    private static async Task<List<string>> GetForeignKeyNamesForColumn(
        MySqlConnection conn, MySqlTransaction? tx, string dbName, string tableName, string columnName)
    {
        var names = new List<string>();
        const string sql = @"SELECT DISTINCT CONSTRAINT_NAME
                             FROM information_schema.KEY_COLUMN_USAGE
                             WHERE TABLE_SCHEMA = @db
                               AND TABLE_NAME   = @tbl
                               AND COLUMN_NAME  = @col
                               AND REFERENCED_TABLE_NAME IS NOT NULL";
        using var cmd = tx != null
            ? new MySqlCommand(sql, conn, tx)
            : new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@db",  dbName);
        cmd.Parameters.AddWithValue("@tbl", tableName);
        cmd.Parameters.AddWithValue("@col", columnName);
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            names.Add(reader.GetString(0));
        return names;
    }
}

// ── DTOs ──────────────────────────────────────────────────────────────────────
public class PullOutDto
{
    public int    UnitId { get; set; }
    public string Column { get; set; } = "";
    public int    ItemId { get; set; }
}

public class AssignDto
{
    public int    UnitId { get; set; }
    public string Column { get; set; } = "";
    public int    ItemId { get; set; }
}

public class ReplaceDto
{
    public int    UnitId    { get; set; }
    public string Column    { get; set; } = "";
    public int?   OldItemId { get; set; }
    public int    NewItemId { get; set; }
}

public class UpdateDto
{
    public int    UnitId { get; set; }
    public string Column { get; set; } = "";
    public string Value  { get; set; } = "";
}

public class UpdateTagDto
{
    public int    UnitId { get; set; }
    public string Tag    { get; set; } = "";
}

public class UpdateLocationDto
{
    public int     UnitId     { get; set; }
    public string  Column     { get; set; } = "";
    public int?    ExistingId { get; set; }
    public string? NewName    { get; set; }
}

public class RegisterUnitDto
{
    public string? Tag         { get; set; }
    public int?    BuildingId  { get; set; }
    public string? NewBuilding { get; set; }
    public int?    RoomId      { get; set; }
    public string? NewRoom     { get; set; }
}

public class ToggleCategoryDto
{
    public string Type   { get; set; } = "";
    public bool   IsCore { get; set; }
}