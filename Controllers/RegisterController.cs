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

        return Ok(new
        {
            nextId = maxId + 1
        });
    }

    [HttpPost("addunit")]
    public async Task<IActionResult> AddUnit([FromBody] AddUnitDto dto)
    {
        bool hasAnyValue =
            dto.SysunitId.HasValue || 
            dto.BuildingId.HasValue ||
            !string.IsNullOrWhiteSpace(dto.NewBuilding) ||
            dto.RoomId.HasValue ||
            !string.IsNullOrWhiteSpace(dto.NewRoom) ||
            dto.MonitorId.HasValue ||
            dto.KeyboardId.HasValue ||
            dto.MouseId.HasValue ||
            dto.LanId.HasValue ||
            dto.AvrId.HasValue ||
            dto.HdmiId.HasValue ||
            dto.PowercordId.HasValue ||
            dto.PowercordCpuId.HasValue;

        if (!hasAnyValue)
            return BadRequest("At least one field is required.");

        // ─────────────────────────────────────────────
        // BUILDING
        // ─────────────────────────────────────────────

        int? buildingId = dto.BuildingId;

        if (!buildingId.HasValue &&
            !string.IsNullOrWhiteSpace(dto.NewBuilding))
        {
            var building = new Building
            {
                Name = dto.NewBuilding.Trim()
            };

            _context.Buildings.Add(building);
            await _context.SaveChangesAsync();

            buildingId = building.Id;
        }

        // ─────────────────────────────────────────────
        // ROOM
        // ─────────────────────────────────────────────

        int? roomId = dto.RoomId;

        if (!roomId.HasValue &&
            !string.IsNullOrWhiteSpace(dto.NewRoom))
        {
            var room = new Room
            {
                Name = dto.NewRoom.Trim()
            };

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            roomId = room.Id;
        }

        // ─────────────────────────────────────────────
        // LOCATION
        // ─────────────────────────────────────────────

        int? locId = null;

        if (buildingId.HasValue && roomId.HasValue)
        {
            var existingLoc = await _context.Locs
                .FirstOrDefaultAsync(l =>
                    l.Buildingid == buildingId.Value &&
                    l.Roomid == roomId.Value);

            if (existingLoc != null)
            {
                locId = existingLoc.Id;
            }
            else
            {
                var loc = new Loc
                {
                    Buildingid = buildingId.Value,
                    Roomid = roomId.Value
                };

                _context.Locs.Add(loc);
                await _context.SaveChangesAsync();

                locId = loc.Id;
            }
        }

        // ─────────────────────────────────────────────
        // PERIPERNALIA
        // ─────────────────────────────────────────────

        int? periId = null;

        if (
            dto.LanId.HasValue ||
            dto.AvrId.HasValue ||
            dto.HdmiId.HasValue ||
            dto.PowercordId.HasValue ||
            dto.PowercordCpuId.HasValue 
        )
        {
            var peri = new Peripernalium
            {
                LanId = dto.LanId,
                AvrId = dto.AvrId,
                HdmiId = dto.HdmiId,
                PowercordId = dto.PowercordId,
                PowercordCpuId = dto.PowercordCpuId
            };

            _context.Peripernalia.Add(peri);
            await _context.SaveChangesAsync();

            periId = peri.Id;
        }

        // ─────────────────────────────────────────────
        // UPDATE STATUS
        // ─────────────────────────────────────────────
        await UpdateStatus(dto.SysunitId, _context.Sysunits);
        await UpdateStatus(dto.MonitorId, _context.Monitors);
        await UpdateStatus(dto.KeyboardId, _context.Keyboards);
        await UpdateStatus(dto.MouseId, _context.Mice);
        await UpdateStatus(dto.LanId, _context.Lans);
        await UpdateStatus(dto.AvrId, _context.Avrs);
        await UpdateStatus(dto.HdmiId, _context.Hdmis);
        await UpdateStatus(dto.PowercordId, _context.Powercords);
        await UpdateStatus(dto.PowercordCpuId, _context.PowercordCpus);

        // ─────────────────────────────────────────────
        // CREATE UNIT
        // ─────────────────────────────────────────────

        var unit = new Unit
        {
            Tag = dto.Tag,
            Locid = locId,
            Sysunitid  = dto.SysunitId,
            MonitorId = dto.MonitorId,
            KeyboardId = dto.KeyboardId,
            MouseId = dto.MouseId,
            PeriId = periId,
            StatusId = 2
        };

        _context.Units.Add(unit);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            id = unit.Id
        });
    }

    // ─────────────────────────────────────────────
    // HELPER METHOD
    // ─────────────────────────────────────────────

    private async Task UpdateStatus<T>(
        int? id,
        DbSet<T> dbSet
    ) where T : class
    {
        if (!id.HasValue)
            return;

        dynamic? item = await dbSet.FindAsync(id.Value);

        if (item != null)
        {
            item.StatusId = 1;
        }
    }
}

public class AddUnitDto
{
    public string? Tag { get; set; }
    public int? SysunitId { get; set; }   

    public int? BuildingId { get; set; }
    public string? NewBuilding { get; set; }

    public int? RoomId { get; set; }
    public string? NewRoom { get; set; }

    public int? MonitorId { get; set; }
    public int? KeyboardId { get; set; }
    public int? MouseId { get; set; }

    public int? LanId { get; set; }
    public int? AvrId { get; set; }
    public int? HdmiId { get; set; }
    public int? PowercordId { get; set; }
    public int? PowercordCpuId { get; set; }
}