using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using inventoryweb.Models;
using Microsoft.EntityFrameworkCore;
using Monitor = inventoryweb.Models.Monitor;

namespace inventoryweb.Controllers;
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{

    private readonly AppDbContext _context;
    public InventoryController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetList()
    {
        var mice = await _context.Mice
            .Include(m => m.Status)
            .Select(m => new {
                category = "Mouse",
                tag = m.Tag,
                serial = m.Serialno,
                unit_no = _context.Units
                    .Where(u => u.MouseId == m.Id)
                    .Select(u => (int?)u.Id)
                    .FirstOrDefault(),
                status = m.Status != null ? m.Status.Status1 : "unknown"
            }).ToListAsync();

        var keyboards = await _context.Keyboards
            .Include(k => k.Status)
            .Select(k => new {
                category = "Keyboard",
                tag = k.Tag,
                serial = k.Serialno,
                unit_no = _context.Units
                    .Where(u => u.KeyboardId == k.Id)
                    .Select(u => (int?)u.Id)
                    .FirstOrDefault(),
                status = k.Status != null ? k.Status.Status1 : "unknown"
            }).ToListAsync();

        var lans = await _context.Lans
            .Include(l => l.Status)
            .Select(l => new {
                category = "Lan",
                tag = l.Tag,
                serial = l.Serialno,
                unit_no = _context.Units
                    .Where(u => u.Peri != null && u.Peri.LanId == l.Id)
                    .Select(u => (int?)u.Id)
                    .FirstOrDefault(),
                status = l.Status != null ? l.Status.Status1 : "unknown"
            }).ToListAsync();

        var monitors = await _context.Monitors
            .Include(m => m.Status)
            .Select(m => new {
                category = "Monitor",
                tag = m.Tag,
                serial = m.Serialno,
                unit_no = _context.Units
                    .Where(u => u.MonitorId == m.Id)
                    .Select(u => (int?)u.Id)
                    .FirstOrDefault(),
                status = m.Status != null ? m.Status.Status1 : "unknown"
            }).ToListAsync();

        var avrs = await _context.Avrs
            .Include(a => a.Status)
            .Select(a => new {
                category = "Avrs",
                tag = a.Tag,
                serial = a.Serialno,
                unit_no = _context.Units
                    .Where(u => u.Peri != null && u.Peri.AvrId == a.Id)
                    .Select(u => (int?)u.Id)
                    .FirstOrDefault(),
                status = a.Status != null ? a.Status.Status1 : "unknown"
            }).ToListAsync();

        var hdmis = await _context.Hdmis
            .Include(h => h.Status)
            .Select(h => new {
                category = "Hdmi",
                tag = h.Tag,
                serial = h.Serialno,
                unit_no = _context.Units
                    .Where(u => u.Peri != null && u.Peri.HdmiId == h.Id)
                    .Select(u => (int?)u.Id)
                    .FirstOrDefault(),
                status = h.Status != null ? h.Status.Status1 : "unknown"
            }).ToListAsync();

        var powercords = await _context.Powercords
            .Include(p => p.Status)
            .Select(p => new {
                category = "Powercord",
                tag = p.Tag,
                serial = p.Serialno,
                unit_no = _context.Units
                    .Where(u => u.Peri != null && u.Peri.PowercordId == p.Id)
                    .Select(u => (int?)u.Id)
                    .FirstOrDefault(),
                status = p.Status != null ? p.Status.Status1 : "unknown"
            }).ToListAsync();

        // TODO: CPU has LocId and Name columns - needs design before adding full support
        var cpus = await _context.Cpus
            .Include(c => c.Status)
            .Select(c => new {
                category = "Cpu",
                tag = c.Tag,
                serial = (string?)null,
                unit_no = (int?)null,
                status = c.Status != null ? c.Status.Status1 : "unknown"
            }).ToListAsync();

        var all = mice.Cast<object>()
            .Concat(keyboards)
            .Concat(lans)
            .Concat(monitors)
            .Concat(avrs)
            .Concat(hdmis)
            .Concat(powercords)
            .Concat(cpus)
            .Select((item, index) => new { no = index + 1, item })
            .ToList();

        return Ok(all);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _context.TypePeris
            .Select(t => new {
                id = t.Id,
                name = t.Type
            }).ToListAsync();

        return Ok(categories);
    }

    [HttpPost("additem")]
    public async Task<IActionResult> AddItem([FromBody] AddItemDto dto)
    {
        var status = await _context.Statuses
            .FirstOrDefaultAsync(s => s.Status1!.ToLower() == dto.Status.ToLower());

        if (status == null) return BadRequest("Invalid status");

        switch (dto.Type.ToLower())
        {
            case "mouse":
                _context.Mice.Add(new Mouse { Tag = dto.Tag, Serialno = dto.Serial, StatusId = status.Id });
                break;
            case "keyboard":
                _context.Keyboards.Add(new Keyboard { Tag = dto.Tag, Serialno = dto.Serial, StatusId = status.Id });
                break;
            case "lan":
                _context.Lans.Add(new Lan { Tag = dto.Tag, Serialno = dto.Serial, StatusId = status.Id });
                break;
            case "monitor":
                _context.Monitors.Add(new Monitor { Tag = dto.Tag, Serialno = dto.Serial, StatusId = status.Id });
                break;
            case "avrs":
                _context.Avrs.Add(new Avr { Tag = dto.Tag, Serialno = dto.Serial, StatusId = status.Id });
                break;
            case "hdmi":
                _context.Hdmis.Add(new Hdmi { Tag = dto.Tag, Serialno = dto.Serial, StatusId = status.Id });
                break;
            case "powercord":
                _context.Powercords.Add(new Powercord { Tag = dto.Tag, Serialno = dto.Serial, StatusId = status.Id });
                break;
            case "cpu":
                _context.Cpus.Add(new Cpu { Tag = dto.Tag, StatusId = status.Id });
                break;
            default:
                return BadRequest("Unknown type");
        }

        await _context.SaveChangesAsync();
        return Ok();
    }
}

    public class AddItemDto
{
    public string Type { get; set; } = "";
    public string Tag { get; set; } = "";
    public string? Serial { get; set; }
    public string Status { get; set; } = "";
}