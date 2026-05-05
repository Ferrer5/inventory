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
        bool hasAnyValue = dto.BuildingId.HasValue || dto.NewBuilding != null ||
                           dto.RoomId.HasValue    || dto.NewRoom != null ||
                           dto.MonitorId.HasValue  || dto.KeyboardId.HasValue ||
                           dto.MouseId.HasValue    || dto.LanId.HasValue ||
                           dto.AvrId.HasValue      || dto.HdmiId.HasValue ||
                           dto.PowercordId.HasValue;

        if (!hasAnyValue) return BadRequest("At least one field is required.");

        // ── resolve building ────────────────────────────────────────────────
        int? buildingId = dto.BuildingId;
        if (buildingId == null && !string.IsNullOrWhiteSpace(dto.NewBuilding))
        {
            var building = new Building { Name = dto.NewBuilding.Trim() };
            _context.Buildings.Add(building);
            await _context.SaveChangesAsync();
            buildingId = building.Id;
        }

        // ── resolve room ────────────────────────────────────────────────────
        int? roomId = dto.RoomId;
        if (roomId == null && !string.IsNullOrWhiteSpace(dto.NewRoom))
        {
            var room = new Room { Name = dto.NewRoom.Trim() };
            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();
            roomId = room.Id;
        }

        // ── resolve loc (only if we have both building + room) ──────────────
        int? locId = null;
        if (buildingId.HasValue && roomId.HasValue)
        {
            var existingLoc = await _context.Locs
                .FirstOrDefaultAsync(l => l.Buildingid == buildingId && l.Roomid == roomId);

            if (existingLoc != null)
            {
                locId = existingLoc.Id;
            }
            else
            {
                var loc = new Loc { Buildingid = buildingId.Value, Roomid = roomId.Value };
                _context.Locs.Add(loc);
                await _context.SaveChangesAsync();
                locId = loc.Id;
            }
        }

        // ── create peripernalia if any peri item provided ───────────────────
        int? periId = null;
        if (dto.LanId.HasValue || dto.AvrId.HasValue ||
            dto.HdmiId.HasValue || dto.PowercordId.HasValue)
        {
            var peri = new Peripernalium
            {
                LanId       = dto.LanId,
                AvrId       = dto.AvrId,
                HdmiId      = dto.HdmiId,
                PowercordId = dto.PowercordId
            };
            _context.Peripernalia.Add(peri);
            await _context.SaveChangesAsync();
            periId = peri.Id;
        }

        // ── mark assigned items as active (status_id = 1) ───────────────────
        if (dto.MonitorId.HasValue)
        {
            var monitor = await _context.Monitors.FindAsync(dto.MonitorId.Value);
            if (monitor != null) monitor.StatusId = 1;
        }
        if (dto.KeyboardId.HasValue)
        {
            var keyboard = await _context.Keyboards.FindAsync(dto.KeyboardId.Value);
            if (keyboard != null) keyboard.StatusId = 1;
        }
        if (dto.MouseId.HasValue)
        {
            var mouse = await _context.Mice.FindAsync(dto.MouseId.Value);
            if (mouse != null) mouse.StatusId = 1;
        }
        if (dto.LanId.HasValue)
        {
            var lan = await _context.Lans.FindAsync(dto.LanId.Value);
            if (lan != null) lan.StatusId = 1;
        }
        if (dto.AvrId.HasValue)
        {
            var avr = await _context.Avrs.FindAsync(dto.AvrId.Value);
            if (avr != null) avr.StatusId = 1;
        }
        if (dto.HdmiId.HasValue)
        {
            var hdmi = await _context.Hdmis.FindAsync(dto.HdmiId.Value);
            if (hdmi != null) hdmi.StatusId = 1;
        }
        if (dto.PowercordId.HasValue)
        {
            var powercord = await _context.Powercords.FindAsync(dto.PowercordId.Value);
            if (powercord != null) powercord.StatusId = 1;
        }

        await _context.SaveChangesAsync();

        // ── create unit ─────────────────────────────────────────────────────
        var unit = new Unit
        {
            Tag        = dto.Tag,          // ← ADDED
            Locid      = locId,
            MonitorId  = dto.MonitorId,
            KeyboardId = dto.KeyboardId,
            MouseId    = dto.MouseId,
            PeriId     = periId,
        };

        _context.Units.Add(unit);
        await _context.SaveChangesAsync();

        return Ok(new { id = unit.Id });
    }
}

public class AddUnitDto
{
    public string? Tag        { get; set; }  // ← ADDED
    public int?    BuildingId  { get; set; }
    public string? NewBuilding { get; set; }
    public int?    RoomId      { get; set; }
    public string? NewRoom     { get; set; }
    public int?    MonitorId   { get; set; }
    public int?    KeyboardId  { get; set; }
    public int?    MouseId     { get; set; }
    public int?    LanId       { get; set; }
    public int?    AvrId       { get; set; }
    public int?    HdmiId      { get; set; }
    public int?    PowercordId { get; set; }
}