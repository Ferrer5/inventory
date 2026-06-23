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
    // Convention: units.{type}_id  (e.g. monitor → monitor_id)
    private static string SlotColumn(string type) => $"{type}_id";

    // Gets the mapping table name for a given category type
    // Convention: u{type}  (e.g. monitor → umonitor)
    private static string MappingTable(string type) => $"u{type}";

    // Gets all items assigned to a unit slot via the mapping table
    // Returns list of { mappingId, itemId, tag, status }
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
    // FIX: added MySqlTransaction? tx parameter so commands inside a transaction
    //      use the connection's active transaction and avoid the
    //      "not the connection's active transaction" error.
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

        // 1. Load all categories
        var categories = await GetCategoriesAsync(conn);

        // 2. Load all units with location and status
        var units = new List<dynamic>();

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

        // 3. For each unit, load slot values then mapped items per category
        var result = new List<object>();

        foreach (var u in unitRows)
        {
            // Load all slot column values for this unit in one query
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

            // Load items per category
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
                slotValues,         // { "monitor": 5, "keyboard": null, ... }
                categories = categoryItems, // { "monitor": [{mappingId,itemId,tag,status}], ... }
            });
        }

        // 4. Return category metadata alongside units so the frontend
        //    can build columns dynamically without a second request
        return Ok(new
        {
            categoryMeta = categories.Select(c => new { type = c.type, displayName = c.displayName }),
            units        = result
        });
    }

    // ── POST /api/unit/assignitem ─────────────────────────────────────────────
    // Assigns a new item to a unit category slot.
    // If slot is empty, allocates a new slot value (uses itemId as slot key).
    // Inserts a row into u{type} mapping table. Sets item active.
    [HttpPost("assignitem")]
    public async Task<IActionResult> AssignItem([FromBody] AssignDto dto)
    {
        var type = dto.Column.ToLower();

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        try
        {
            // Validate type exists
            using var typeCheck = new MySqlCommand(
                "SELECT COUNT(*) FROM type_peri WHERE type = @type", conn, tx);
            typeCheck.Parameters.AddWithValue("@type", type);
            if (Convert.ToInt32(await typeCheck.ExecuteScalarAsync()) == 0)
                return BadRequest("Unknown category type");

            // FIX: pass tx so GetSlotValue uses the active transaction
            var slotVal = await GetSlotValue(conn, dto.UnitId, type, tx);

            // If no slot yet, use itemId as the slot value (first item defines the slot)
            if (!slotVal.HasValue)
            {
                await SetSlotValue(conn, dto.UnitId, type, dto.ItemId, tx);
                slotVal = dto.ItemId;
            }

            // Insert into mapping table
            var mappingTable = EscapeIdentifier(MappingTable(type));
            using var insertCmd = new MySqlCommand(
                $"INSERT INTO `{mappingTable}` (record_id, item_id) VALUES (@recordId, @itemId)",
                conn, tx);
            insertCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
            insertCmd.Parameters.AddWithValue("@itemId", dto.ItemId);
            await insertCmd.ExecuteNonQueryAsync();

            // Set item active (status_id = 1)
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
    // Removes one item from a unit category slot.
    // Deletes the mapping row. Sets item inactive.
    // If it was the last item in the slot, clears the slot column too.
    [HttpPost("pullout")]
    public async Task<IActionResult> PullOut([FromBody] PullOutDto dto)
    {
        var type = dto.Column.ToLower();

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        try
        {
            // FIX: pass tx so GetSlotValue uses the active transaction
            var slotVal = await GetSlotValue(conn, dto.UnitId, type, tx);
            if (!slotVal.HasValue)
                return BadRequest("No slot assigned for this category");

            var mappingTable = EscapeIdentifier(MappingTable(type));

            // Delete the specific mapping row
            using var deleteCmd = new MySqlCommand(
                $"DELETE FROM `{mappingTable}` WHERE record_id = @recordId AND item_id = @itemId",
                conn, tx);
            deleteCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
            deleteCmd.Parameters.AddWithValue("@itemId", dto.ItemId);
            await deleteCmd.ExecuteNonQueryAsync();

            // Set item inactive (status_id = 2)
            await SetItemStatusRaw(conn, type, dto.ItemId, 2, tx);

            // Check if any items remain in this slot
            using var countCmd = new MySqlCommand(
                $"SELECT COUNT(*) FROM `{mappingTable}` WHERE record_id = @recordId",
                conn, tx);
            countCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
            var remaining = Convert.ToInt32(await countCmd.ExecuteScalarAsync());

            // If slot is now empty, clear the slot column on units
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
    // Swaps one item for another within the same slot.
    // Old item → inactive, new item → active. Mapping row updated.
    [HttpPost("replaceitem")]
    public async Task<IActionResult> ReplaceItem([FromBody] ReplaceDto dto)
    {
        var type = dto.Column.ToLower();

        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        try
        {
            // FIX: pass tx so GetSlotValue uses the active transaction
            var slotVal = await GetSlotValue(conn, dto.UnitId, type, tx);
            if (!slotVal.HasValue)
                return BadRequest("No slot assigned for this category");

            var mappingTable = EscapeIdentifier(MappingTable(type));

            if (dto.OldItemId.HasValue)
            {
                // Remove old mapping row
                using var deleteCmd = new MySqlCommand(
                    $"DELETE FROM `{mappingTable}` WHERE record_id = @recordId AND item_id = @itemId",
                    conn, tx);
                deleteCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
                deleteCmd.Parameters.AddWithValue("@itemId", dto.OldItemId.Value);
                await deleteCmd.ExecuteNonQueryAsync();

                // Set old item inactive
                await SetItemStatusRaw(conn, type, dto.OldItemId.Value, 2, tx);
            }

            // Insert new mapping row
            using var insertCmd = new MySqlCommand(
                $"INSERT INTO `{mappingTable}` (record_id, item_id) VALUES (@recordId, @itemId)",
                conn, tx);
            insertCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
            insertCmd.Parameters.AddWithValue("@itemId", dto.NewItemId);
            await insertCmd.ExecuteNonQueryAsync();

            // Set new item active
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
    // Deletes a unit. For every category slot that has items:
    //   - sets all mapped items inactive
    //   - deletes all mapping rows
    //   - clears the slot column
    // Then removes the unit and its loc if applicable.
    [HttpDelete("delete/{id}")]
    public async Task<IActionResult> DeleteUnit(int id)
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        try
        {
            // FIX: pass tx so GetCategoriesAsync uses the active transaction
            var categories = await GetCategoriesAsync(conn, tx);

            foreach (var (type, _) in categories)
            {
                var slotVal = await GetSlotValue(conn, id, type, tx);
                if (!slotVal.HasValue) continue;

                var mappingTable = EscapeIdentifier(MappingTable(type));

                // Get all items in this slot
                using var itemsCmd = new MySqlCommand(
                    $"SELECT item_id FROM `{mappingTable}` WHERE record_id = @recordId",
                    conn, tx);
                itemsCmd.Parameters.AddWithValue("@recordId", slotVal.Value);

                var itemIds = new List<int>();
                using (var reader = await itemsCmd.ExecuteReaderAsync())
                    while (await reader.ReadAsync())
                        itemIds.Add(reader.GetInt32(0));

                // Set each item inactive
                foreach (var itemId in itemIds)
                    await SetItemStatusRaw(conn, type, itemId, 2, tx);

                // Delete all mapping rows for this slot
                using var deleteCmd = new MySqlCommand(
                    $"DELETE FROM `{mappingTable}` WHERE record_id = @recordId",
                    conn, tx);
                deleteCmd.Parameters.AddWithValue("@recordId", slotVal.Value);
                await deleteCmd.ExecuteNonQueryAsync();
            }

            // Get locid before deleting unit
            using var locCmd = new MySqlCommand(
                "SELECT locid FROM units WHERE id = @id", conn, tx);
            locCmd.Parameters.AddWithValue("@id", id);
            var locIdVal = await locCmd.ExecuteScalarAsync();
            int? locId = (locIdVal == null || locIdVal == DBNull.Value)
                ? null : Convert.ToInt32(locIdVal);

            // Delete the unit
            using var deleteUnit = new MySqlCommand(
                "DELETE FROM units WHERE id = @id", conn, tx);
            deleteUnit.Parameters.AddWithValue("@id", id);
            await deleteUnit.ExecuteNonQueryAsync();

            // Clean up loc if it exists
            if (locId.HasValue)
            {
                // Clear any sysunit rows referencing this loc first,
                // otherwise fk_sysunit_loc FK constraint blocks the DELETE.
                using var clearSysUnit = new MySqlCommand(
                    "UPDATE sysunit SET locid = NULL WHERE locid = @locId", conn, tx);
                clearSysUnit.Parameters.AddWithValue("@locId", locId.Value);
                await clearSysUnit.ExecuteNonQueryAsync();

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
    // Creates a new unit row. No items assigned yet — use assignitem after.
    // Accepts either existing BuildingId/RoomId or NewBuilding/NewRoom strings.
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
                // Check if it already exists
                using var existCheck = new MySqlCommand(
                    "SELECT id FROM building WHERE LOWER(name) = LOWER(@name) LIMIT 1",
                    conn, tx);
                existCheck.Parameters.AddWithValue("@name", dto.NewBuilding.Trim());
                var existing = await existCheck.ExecuteScalarAsync();

                if (existing != null)
                {
                    buildingId = Convert.ToInt32(existing);
                }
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
                {
                    roomId = Convert.ToInt32(existing);
                }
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
                {
                    locId = Convert.ToInt32(existingLoc);
                }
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

            // ── Insert unit (Inactive by default) ─────────────────────────────
            using var insertUnit = new MySqlCommand(
                "INSERT INTO units (tag, status_id, locid) VALUES (@tag, 2, @locid)",
                conn, tx);
            insertUnit.Parameters.AddWithValue("@tag",
                string.IsNullOrWhiteSpace(dto.Tag) ? DBNull.Value : dto.Tag.Trim());
            insertUnit.Parameters.AddWithValue("@locid",
                locId.HasValue ? locId.Value : DBNull.Value);
            await insertUnit.ExecuteNonQueryAsync();

            var newUnitId = (int)insertUnit.LastInsertedId;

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
 
    // ── POST /api/unit/togglecategory ─────────────────────────────────────────
    // Toggles a category's membership in the Unit page.
    // iscoretype = 1 → shows as a column on units, included in register panel
    // iscoretype = 0 → hidden from units, still exists in inventory
    // No data is deleted — mapping rows and items are preserved either way.
    [HttpPost("togglecategory")]
    public async Task<IActionResult> ToggleCategory([FromBody] ToggleCategoryDto dto)
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();
 
        // Validate type exists
        using var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE type = @type", conn);
        typeCheck.Parameters.AddWithValue("@type", dto.Type);
        if (Convert.ToInt32(await typeCheck.ExecuteScalarAsync()) == 0)
            return BadRequest("Unknown type");
 
        // Update iscoretype flag only — no table changes, no data changes
        using var updateCmd = new MySqlCommand(
            "UPDATE type_peri SET iscoretype = @val WHERE type = @type", conn);
        updateCmd.Parameters.AddWithValue("@val",  dto.IsCore ? 1 : 0);
        updateCmd.Parameters.AddWithValue("@type", dto.Type);
        await updateCmd.ExecuteNonQueryAsync();
 
        return Ok(new { type = dto.Type, isCoreType = dto.IsCore });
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