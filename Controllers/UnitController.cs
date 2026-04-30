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

    [HttpGet("list")]
    public async Task<IActionResult> GetUnits()
    {
        var units = await _context.Units
        .Include(u => u.Monitor).ThenInclude(m => m!.Status)
        .Include(u => u.Keyboard).ThenInclude(k => k!.Status)
        .Include(u => u.Mouse).ThenInclude(m => m!.Status)
        .Include(u => u.Peri).ThenInclude(p => p!.Lan).ThenInclude(l => l!.Status)
        .Include(u => u.Peri).ThenInclude(p => p!.Avr).ThenInclude(a => a!.Status)
        .Include(u => u.Peri).ThenInclude(p => p!.Hdmi).ThenInclude(h => h!.Status)
        .Include(u => u.Peri).ThenInclude(p => p!.Powercord).ThenInclude(pc => pc!.Status)
        .Include(u => u.Loc).ThenInclude(l => l!.Room)
        .Include(u => u.Loc).ThenInclude(l => l!.Building)
        .ToListAsync();

        var result = units.Select(u => new {
            id = u.Id,
            pc_set = "PC-" + u.Id.ToString("D3"),
            room = u.Loc?.Room?.Name,
            building = u.Loc?.Building?.Name,
            monitor_id = u.MonitorId,
            monitor = u.Monitor?.Tag,
            monitor_status = u.Monitor?.Status?.Status1,
            keyboard_id = u.KeyboardId,
            keyboard = u.Keyboard?.Tag,
            keyboard_status = u.Keyboard?.Status?.Status1,
            mouse_id = u.MouseId,
            mouse = u.Mouse?.Tag,
            mouse_status = u.Mouse?.Status?.Status1,
            peri_id = u.PeriId,
            lan_id = u.Peri?.LanId,
            lan = u.Peri?.Lan?.Tag,
            lan_status = u.Peri?.Lan?.Status?.Status1,
            avr_id = u.Peri?.AvrId,
            avr = u.Peri?.Avr?.Tag,
            avr_status = u.Peri?.Avr?.Status?.Status1,
            hdmi_id = u.Peri?.HdmiId,
            hdmi = u.Peri?.Hdmi?.Tag,
            hdmi_status = u.Peri?.Hdmi?.Status?.Status1,
            powercord_id = u.Peri?.PowercordId,
            powercord = u.Peri?.Powercord?.Tag,
            powercord_status = u.Peri?.Powercord?.Status?.Status1,
        }).ToList();

        return Ok(result);
    }

    [HttpPost("swap")]
    public async Task<IActionResult> SwapItems([FromBody] SwapDto dto)
    {
        var unitA = await _context.Units.Include(u => u.Peri).FirstOrDefaultAsync(u => u.Id == dto.UnitAId);
        var unitB = await _context.Units.Include(u => u.Peri).FirstOrDefaultAsync(u => u.Id == dto.UnitBId);

        if (unitA == null || unitB == null) return BadRequest("Unit not found");

        switch (dto.Column.ToLower())
        {
            case "monitor":
                (unitA.MonitorId, unitB.MonitorId) = (unitB.MonitorId, unitA.MonitorId);
                break;
            case "keyboard":
                (unitA.KeyboardId, unitB.KeyboardId) = (unitB.KeyboardId, unitA.KeyboardId);
                break;
            case "mouse":
                (unitA.MouseId, unitB.MouseId) = (unitB.MouseId, unitA.MouseId);
                break;
            case "lan":
                if (unitA.Peri != null && unitB.Peri != null)
                    (unitA.Peri.LanId, unitB.Peri.LanId) = (unitB.Peri.LanId, unitA.Peri.LanId);
                break;
            case "avr":
                if (unitA.Peri != null && unitB.Peri != null)
                    (unitA.Peri.AvrId, unitB.Peri.AvrId) = (unitB.Peri.AvrId, unitA.Peri.AvrId);
                break;
            case "hdmi":
                if (unitA.Peri != null && unitB.Peri != null)
                    (unitA.Peri.HdmiId, unitB.Peri.HdmiId) = (unitB.Peri.HdmiId, unitA.Peri.HdmiId);
                break;
            case "powercord":
                if (unitA.Peri != null && unitB.Peri != null)
                    (unitA.Peri.PowercordId, unitB.Peri.PowercordId) = (unitB.Peri.PowercordId, unitA.Peri.PowercordId);
                break;
            default:
                return BadRequest("Unknown column");
        }

        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpPost("pullout")]
    public async Task<IActionResult> PullOut([FromBody] PullOutDto dto)
    {
        var unit = await _context.Units
            .Include(u => u.Peri)
            .FirstOrDefaultAsync(u => u.Id == dto.UnitId);

        if (unit == null) return BadRequest("Unit not found");

        switch (dto.Column.ToLower())
        {
            case "monitor":
                unit.MonitorId = null;
                break;
            case "keyboard":
                unit.KeyboardId = null;
                break;
            case "mouse":
                unit.MouseId = null;
                break;
            case "lan":
                if (unit.Peri != null) unit.Peri.LanId = null;
                break;
            case "avr":
                if (unit.Peri != null) unit.Peri.AvrId = null;
                break;
            case "hdmi":
                if (unit.Peri != null) unit.Peri.HdmiId = null;
                break;
            case "powercord":
                if (unit.Peri != null) unit.Peri.PowercordId = null;
                break;
            default:
                return BadRequest("Unknown column");
        }

        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpGet("available/{column}")]
    public async Task<IActionResult> GetAvailable(string column)
    {
        switch (column.ToLower())
        {
            case "monitor":
                var monitors = await _context.Monitors
                    .Where(m => !_context.Units.Any(u => u.MonitorId == m.Id))
                    .Select(m => new { id = m.Id, tag = m.Tag })
                    .ToListAsync();
                return Ok(monitors);

            case "keyboard":
                var keyboards = await _context.Keyboards
                    .Where(k => !_context.Units.Any(u => u.KeyboardId == k.Id))
                    .Select(k => new { id = k.Id, tag = k.Tag })
                    .ToListAsync();
                return Ok(keyboards);

            case "mouse":
                var mice = await _context.Mice
                    .Where(m => !_context.Units.Any(u => u.MouseId == m.Id))
                    .Select(m => new { id = m.Id, tag = m.Tag })
                    .ToListAsync();
                return Ok(mice);

            case "lan":
                var lans = await _context.Lans
                    .Where(l => !_context.Peripernalia.Any(p => p.LanId == l.Id))
                    .Select(l => new { id = l.Id, tag = l.Tag })
                    .ToListAsync();
                return Ok(lans);

            case "avr":
                var avrs = await _context.Avrs
                    .Where(a => !_context.Peripernalia.Any(p => p.AvrId == a.Id))
                    .Select(a => new { id = a.Id, tag = a.Tag })
                    .ToListAsync();
                return Ok(avrs);

            case "hdmi":
                var hdmis = await _context.Hdmis
                    .Where(h => !_context.Peripernalia.Any(p => p.HdmiId == h.Id))
                    .Select(h => new { id = h.Id, tag = h.Tag })
                    .ToListAsync();
                return Ok(hdmis);

            case "powercord":
                var powercords = await _context.Powercords
                    .Where(p => !_context.Peripernalia.Any(pp => pp.PowercordId == p.Id))
                    .Select(p => new { id = p.Id, tag = p.Tag })
                    .ToListAsync();
                return Ok(powercords);

            default:
                return BadRequest("Unknown column");
        }
    }
    [HttpPost("assign")]
    public async Task<IActionResult> AssignItem([FromBody] AssignDto dto)
    {
        var unit = await _context.Units
            .Include(u => u.Peri)
            .FirstOrDefaultAsync(u => u.Id == dto.UnitId);

        if (unit == null) return BadRequest("Unit not found");

        switch (dto.Column.ToLower())
        {
            case "monitor":
                unit.MonitorId = dto.ItemId;
                break;
            case "keyboard":
                unit.KeyboardId = dto.ItemId;
                break;
            case "mouse":
                unit.MouseId = dto.ItemId;
                break;
            case "lan":
                if (unit.Peri != null) unit.Peri.LanId = dto.ItemId;
                break;
            case "avr":
                if (unit.Peri != null) unit.Peri.AvrId = dto.ItemId;
                break;
            case "hdmi":
                if (unit.Peri != null) unit.Peri.HdmiId = dto.ItemId;
                break;
            case "powercord":
                if (unit.Peri != null) unit.Peri.PowercordId = dto.ItemId;
                break;
            default:
                return BadRequest("Unknown column");
        }

        await _context.SaveChangesAsync();
        return Ok();
    }
}

public class SwapDto
{
    public int UnitAId { get; set; }
    public int UnitBId { get; set; }
    public string Column { get; set; } = "";
}

public class PullOutDto
{
    public int UnitId { get; set; }
    public string Column { get; set; } = "";
}

public class AssignDto
{
    public int UnitId { get; set; }
    public string Column { get; set; } = "";
    public int ItemId { get; set; }
}