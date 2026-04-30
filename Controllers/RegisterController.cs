using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using inventoryweb.Models;
using Microsoft.EntityFrameworkCore;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RegisterUnitController : ControllerBase
{
    private readonly AppDbContext _context;

    public RegisterUnitController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("nextid")]
    public async Task<IActionResult> GetNextId()
    {
        var maxId = await _context.Units.MaxAsync(u => (int?)u.Id) ?? 0;
        return Ok(new { nextId = maxId + 1 });
    }

    [HttpPost("addunit")]
    public async Task<IActionResult> AddUnit([FromBody] AddUnitDto dto)
    {
        // check at least one field has a value
        bool hasAnyValue = dto.Room.HasValue || dto.MonitorId.HasValue || 
                           dto.KeyboardId.HasValue || dto.MouseId.HasValue ||
                           dto.LanId.HasValue || dto.AvrId.HasValue || 
                           dto.HdmiId.HasValue || dto.PowercordId.HasValue;

        if (!hasAnyValue) return BadRequest("At least one field is required.");

        // create peripernalia only if any peri item provided
        int? periId = null;
        if (dto.LanId.HasValue || dto.AvrId.HasValue || 
            dto.HdmiId.HasValue || dto.PowercordId.HasValue)
        {
            var peri = new Peripernalium
            {
                LanId = dto.LanId,
                AvrId = dto.AvrId,
                HdmiId = dto.HdmiId,
                PowercordId = dto.PowercordId
            };
            _context.Peripernalia.Add(peri);
            await _context.SaveChangesAsync();
            periId = peri.Id;
        }

        var unit = new Unit
        {
            //Room = dto.Room,
            MonitorId = dto.MonitorId,
            KeyboardId = dto.KeyboardId,
            MouseId = dto.MouseId,
            PeriId = periId,
        };

        _context.Units.Add(unit);
        await _context.SaveChangesAsync();

        return Ok(new { id = unit.Id });
    }
}

public class AddUnitDto
{
    public int? Room { get; set; }
    public int? MonitorId { get; set; }
    public int? KeyboardId { get; set; }
    public int? MouseId { get; set; }
    public int? LanId { get; set; }
    public int? AvrId { get; set; }
    public int? HdmiId { get; set; }
    public int? PowercordId { get; set; }
}