using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using inventoryweb.Data;
using inventoryweb.Models;
using Monitor = inventoryweb.Models.Monitor;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UnitController : ControllerBase
{
    private readonly AppDbContext _context;

    public UnitController(AppDbContext context)
    {
        _context = context;
    }

    // ── List ─────────────────────────────────────────────────────────────────
    [HttpGet("list")]
    public async Task<IActionResult> GetUnits()
    {
        var units = await _context.Units
            .Include(u => u.Sysunit).ThenInclude(s => s!.Status)   // ← FIX: include Sysunit Status
            .Include(u => u.Monitor).ThenInclude(m => m!.Status)
            .Include(u => u.Keyboard).ThenInclude(k => k!.Status)
            .Include(u => u.Mouse).ThenInclude(m => m!.Status)
            .Include(u => u.Peri).ThenInclude(p => p!.Lan).ThenInclude(l => l!.Status)
            .Include(u => u.Peri).ThenInclude(p => p!.Avr).ThenInclude(a => a!.Status)
            .Include(u => u.Peri).ThenInclude(p => p!.Hdmi).ThenInclude(h => h!.Status)
            .Include(u => u.Peri).ThenInclude(p => p!.Powercord).ThenInclude(pc => pc!.Status)
            .Include(u => u.Peri).ThenInclude(p => p!.PowercordCpu).ThenInclude(pc => pc!.Status)
            .Include(u => u.Loc).ThenInclude(l => l!.Room)
            .Include(u => u.Loc).ThenInclude(l => l!.Building)
            .Include(u => u.Status)
            .ToListAsync();

        var result = units.Select(u => new {
            id               = u.Id,
            tag              = u.Tag,
            status           = u.Status?.Status1,
            sysunit_id       = u.Sysunitid,
            sysunit          = u.Sysunit?.Tag,
            sysunit_status   = u.Sysunit?.Status?.Status1,   // ← FIX: was missing
            room             = u.Loc?.Room?.Name,
            building         = u.Loc?.Building?.Name,
            monitor_id       = u.MonitorId,
            monitor          = u.Monitor?.Tag,
            monitor_status   = u.Monitor?.Status?.Status1,
            keyboard_id      = u.KeyboardId,
            keyboard         = u.Keyboard?.Tag,
            keyboard_status  = u.Keyboard?.Status?.Status1,
            mouse_id         = u.MouseId,
            mouse            = u.Mouse?.Tag,
            mouse_status     = u.Mouse?.Status?.Status1,
            peri_id          = u.PeriId,
            lan_id           = u.Peri?.LanId,
            lan              = u.Peri?.Lan?.Tag,
            lan_status       = u.Peri?.Lan?.Status?.Status1,
            avr_id           = u.Peri?.AvrId,
            avr              = u.Peri?.Avr?.Tag,
            avr_status       = u.Peri?.Avr?.Status?.Status1,
            hdmi_id          = u.Peri?.HdmiId,
            hdmi             = u.Peri?.Hdmi?.Tag,
            hdmi_status      = u.Peri?.Hdmi?.Status?.Status1,
            powercord_id     = u.Peri?.PowercordId,
            powercord        = u.Peri?.Powercord?.Tag,
            powercord_status = u.Peri?.Powercord?.Status?.Status1,
            powercord_cpu_id     = u.Peri?.PowercordCpuId,
            powercord_cpu        = u.Peri?.PowercordCpu?.Tag,
            powercord_cpu_status = u.Peri?.PowercordCpu?.Status?.Status1,
        }).ToList();

        return Ok(result);
    }

    // ── Pull out (detach item from unit + set item inactive) ─────────────────
    [HttpPost("pullout")]
    public async Task<IActionResult> PullOut([FromBody] PullOutDto dto)
    {
        var unit = await _context.Units
            .Include(u => u.Peri)
            .FirstOrDefaultAsync(u => u.Id == dto.UnitId);

        if (unit == null) return BadRequest("Unit not found");

        switch (dto.Column.ToLower())
        {
            case "sysunit":
                if (dto.ItemId.HasValue)
                    await SetItemStatus(_context.Sysunits, dto.ItemId.Value, 2);
                unit.Sysunitid = null;
                break;
            case "monitor":
                if (dto.ItemId.HasValue)
                    await SetItemStatus(_context.Monitors, dto.ItemId.Value, 2);
                unit.MonitorId = null;
                break;
            case "keyboard":
                if (dto.ItemId.HasValue)
                    await SetItemStatus(_context.Keyboards, dto.ItemId.Value, 2);
                unit.KeyboardId = null;
                break;
            case "mouse":
                if (dto.ItemId.HasValue)
                    await SetItemStatus(_context.Mice, dto.ItemId.Value, 2);
                unit.MouseId = null;
                break;
            case "lan":
                if (unit.Peri != null)
                {
                    if (dto.ItemId.HasValue)
                        await SetItemStatus(_context.Lans, dto.ItemId.Value, 2);
                    unit.Peri.LanId = null;
                }
                break;
            case "avr":
                if (unit.Peri != null)
                {
                    if (dto.ItemId.HasValue)
                        await SetItemStatus(_context.Avrs, dto.ItemId.Value, 2);
                    unit.Peri.AvrId = null;
                }
                break;
            case "hdmi":
                if (unit.Peri != null)
                {
                    if (dto.ItemId.HasValue)
                        await SetItemStatus(_context.Hdmis, dto.ItemId.Value, 2);
                    unit.Peri.HdmiId = null;
                }
                break;
            case "powercord":
                if (unit.Peri != null)
                {
                    if (dto.ItemId.HasValue)
                        await SetItemStatus(_context.Powercords, dto.ItemId.Value, 2);
                    unit.Peri.PowercordId = null;
                }
                break;
            case "powercordcpu":
                if (unit.Peri != null)
                {
                    if (dto.ItemId.HasValue)
                        await SetItemStatus(_context.PowercordCpus, dto.ItemId.Value, 2);
                    unit.Peri.PowercordCpuId = null;
                }
                break;
            default:
                return BadRequest("Unknown column");
        }

        await _context.SaveChangesAsync();
        return Ok();
    }

    // ── Assign item to unit (+ set item active) ───────────────────────────────
    [HttpPost("assignitem")]
    public async Task<IActionResult> AssignItem([FromBody] AssignDto dto)
    {
        var unit = await _context.Units
            .Include(u => u.Peri)
            .FirstOrDefaultAsync(u => u.Id == dto.UnitId);

        if (unit == null) return BadRequest("Unit not found");

        switch (dto.Column.ToLower())
        {
            case "sysunit":
                await SetItemStatus(_context.Sysunits, dto.ItemId, 1);
                unit.Sysunitid = dto.ItemId;
                break;
            case "monitor":
                await SetItemStatus(_context.Monitors, dto.ItemId, 1);
                unit.MonitorId = dto.ItemId;
                break;
            case "keyboard":
                await SetItemStatus(_context.Keyboards, dto.ItemId, 1);
                unit.KeyboardId = dto.ItemId;
                break;
            case "mouse":
                await SetItemStatus(_context.Mice, dto.ItemId, 1);
                unit.MouseId = dto.ItemId;
                break;
            case "lan":
                await SetItemStatus(_context.Lans, dto.ItemId, 1);
                if (unit.Peri != null)
                    unit.Peri.LanId = dto.ItemId;
                else
                    unit.Peri = new Peripernalium { LanId = dto.ItemId };
                break;
            case "avr":
                await SetItemStatus(_context.Avrs, dto.ItemId, 1);
                if (unit.Peri != null)
                    unit.Peri.AvrId = dto.ItemId;
                else
                    unit.Peri = new Peripernalium { AvrId = dto.ItemId };
                break;
            case "hdmi":
                await SetItemStatus(_context.Hdmis, dto.ItemId, 1);
                if (unit.Peri != null)
                    unit.Peri.HdmiId = dto.ItemId;
                else
                    unit.Peri = new Peripernalium { HdmiId = dto.ItemId };
                break;
            case "powercord":
                await SetItemStatus(_context.Powercords, dto.ItemId, 1);
                if (unit.Peri != null)
                    unit.Peri.PowercordId = dto.ItemId;
                else
                    unit.Peri = new Peripernalium { PowercordId = dto.ItemId };
                break;

            case "powercordcpu":
                await SetItemStatus(_context.PowercordCpus, dto.ItemId, 1);
                if (unit.Peri != null)
                    unit.Peri.PowercordCpuId = dto.ItemId;
                else
                    unit.Peri = new Peripernalium { PowercordCpuId = dto.ItemId };
                break;
            default:
                return BadRequest("Unknown column");
        }

        await _context.SaveChangesAsync();
        return Ok();
    }

    // ── Replace item (old → inactive, new → active) ───────────────────────────
    [HttpPost("replaceitem")]
    public async Task<IActionResult> ReplaceItem([FromBody] ReplaceDto dto)
    {
        var unit = await _context.Units
            .Include(u => u.Peri)
            .FirstOrDefaultAsync(u => u.Id == dto.UnitId);

        if (unit == null) return BadRequest("Unit not found");

        switch (dto.Column.ToLower())
        {
            case "sysunit":
                if (dto.OldItemId.HasValue)
                    await SetItemStatus(_context.Sysunits, dto.OldItemId.Value, 2);
                await SetItemStatus(_context.Sysunits, dto.NewItemId, 1);
                unit.Sysunitid = dto.NewItemId;
                break;
            case "monitor":
                if (dto.OldItemId.HasValue)
                    await SetItemStatus(_context.Monitors, dto.OldItemId.Value, 2);
                await SetItemStatus(_context.Monitors, dto.NewItemId, 1);
                unit.MonitorId = dto.NewItemId;
                break;
            case "keyboard":
                if (dto.OldItemId.HasValue)
                    await SetItemStatus(_context.Keyboards, dto.OldItemId.Value, 2);
                await SetItemStatus(_context.Keyboards, dto.NewItemId, 1);
                unit.KeyboardId = dto.NewItemId;
                break;
            case "mouse":
                if (dto.OldItemId.HasValue)
                    await SetItemStatus(_context.Mice, dto.OldItemId.Value, 2);
                await SetItemStatus(_context.Mice, dto.NewItemId, 1);
                unit.MouseId = dto.NewItemId;
                break;
            case "lan":
                if (unit.Peri != null)
                {
                    if (dto.OldItemId.HasValue)
                        await SetItemStatus(_context.Lans, dto.OldItemId.Value, 2);
                    await SetItemStatus(_context.Lans, dto.NewItemId, 1);
                    unit.Peri.LanId = dto.NewItemId;
                }
                break;
            case "avr":
                if (unit.Peri != null)
                {
                    if (dto.OldItemId.HasValue)
                        await SetItemStatus(_context.Avrs, dto.OldItemId.Value, 2);
                    await SetItemStatus(_context.Avrs, dto.NewItemId, 1);
                    unit.Peri.AvrId = dto.NewItemId;
                }
                break;
            case "hdmi":
                if (unit.Peri != null)
                {
                    if (dto.OldItemId.HasValue)
                        await SetItemStatus(_context.Hdmis, dto.OldItemId.Value, 2);
                    await SetItemStatus(_context.Hdmis, dto.NewItemId, 1);
                    unit.Peri.HdmiId = dto.NewItemId;
                }
                break;
            case "powercord":
                if (unit.Peri != null)
                {
                    if (dto.OldItemId.HasValue)
                        await SetItemStatus(_context.Powercords, dto.OldItemId.Value, 2);
                    await SetItemStatus(_context.Powercords, dto.NewItemId, 1);
                    unit.Peri.PowercordId = dto.NewItemId;
                }
                break;

            case "powercordcpu":
                if (unit.Peri != null)
                {
                    if (dto.OldItemId.HasValue)
                        await SetItemStatus(_context.PowercordCpus, dto.OldItemId.Value, 2);
                    await SetItemStatus(_context.PowercordCpus, dto.NewItemId, 1);
                    unit.Peri.PowercordCpuId = dto.NewItemId;
                }
                break;
            default:
                return BadRequest("Unknown column");
        }

        await _context.SaveChangesAsync();
        return Ok();
    }

    // ── Update unit status ────────────────────────────────────────────────────
    [HttpPost("update")]
    public async Task<IActionResult> UpdateUnit([FromBody] UpdateDto dto)
    {
        var unit = await _context.Units.FindAsync(dto.UnitId);
        if (unit == null) return BadRequest("Unit not found");

        if (dto.Column.ToLower() == "status")
        {
            var status = await _context.Statuses
                .FirstOrDefaultAsync(s => s.Status1 != null && s.Status1.ToLower() == dto.Value.ToLower());

            if (status == null) return BadRequest("Status not found");

            unit.StatusId = status.Id;
        }

        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("updatetag")]
    public async Task<IActionResult> UpdateTag([FromBody] UpdateTagDto dto)
    {
        var unit = await _context.Units.FindAsync(dto.UnitId);
        if (unit == null) return BadRequest("Unit not found");
        unit.Tag = dto.Tag;
        await _context.SaveChangesAsync();
        return Ok();
    }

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

    [HttpDelete("delete/{id}")]
    public async Task<IActionResult> DeleteUnit(int id)
    {
        var unit = await _context.Units
            .Include(u => u.Peri)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (unit == null) return NotFound();
    
        // ── Reset all item statuses back to inactive (2) ──
        if (unit.MonitorId.HasValue)   await SetItemStatus(_context.Monitors,   unit.MonitorId.Value,  2);
        if (unit.KeyboardId.HasValue)  await SetItemStatus(_context.Keyboards,  unit.KeyboardId.Value, 2);
        if (unit.MouseId.HasValue)     await SetItemStatus(_context.Mice,       unit.MouseId.Value,    2);
        if (unit.Sysunitid.HasValue)   await SetItemStatus(_context.Sysunits,   unit.Sysunitid.Value,  2);
    
        if (unit.Peri != null)
        {
            if (unit.Peri.LanId.HasValue)       await SetItemStatus(_context.Lans,       unit.Peri.LanId.Value,       2);
            if (unit.Peri.AvrId.HasValue)       await SetItemStatus(_context.Avrs,       unit.Peri.AvrId.Value,       2);
            if (unit.Peri.HdmiId.HasValue)      await SetItemStatus(_context.Hdmis,      unit.Peri.HdmiId.Value,      2);
            if (unit.Peri.PowercordId.HasValue) await SetItemStatus(_context.Powercords, unit.Peri.PowercordId.Value, 2);
            if (unit.Peri.PowercordCpuId.HasValue) await SetItemStatus(_context.PowercordCpus, unit.Peri.PowercordCpuId.Value, 2);
    
            _context.Peripernalia.Remove(unit.Peri);
        }
    
        if (unit.Locid.HasValue)
        {
            var sysUnit = await _context.Sysunits
                .FirstOrDefaultAsync(s => s.Locid == unit.Locid.Value);
            if (sysUnit != null) sysUnit.Locid = null;
    
            var loc = await _context.Locs.FindAsync(unit.Locid.Value);
            if (loc != null) _context.Locs.Remove(loc);
        }
    
        _context.Units.Remove(unit);
        await _context.SaveChangesAsync();
        return Ok();
    }
    private async Task SetItemStatus<T>(DbSet<T> dbSet, int id, int statusId)
        where T : class, IHasStatus
    {
        var item = await dbSet.FindAsync(id);
        if (item != null) item.StatusId = statusId;
    }
}

// ── DTOs ──────────────────────────────────────────────────────────────────────
public class PullOutDto
{
    public int    UnitId { get; set; }
    public string Column { get; set; } = "";
    public int?   ItemId { get; set; }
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