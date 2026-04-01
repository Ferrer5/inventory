using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using inventoryweb.Data;
using inventoryweb.Models.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Monitor = inventoryweb.Models.Monitor;
using Keyboard = inventoryweb.Models.Keyboard;
using Mouse = inventoryweb.Models.Mouse;
using Avr = inventoryweb.Models.Avr;
using Hdmi = inventoryweb.Models.Hdmi;
using Lan = inventoryweb.Models.Lan;
using Powercord = inventoryweb.Models.Powercord;
using Unit = inventoryweb.Models.Unit;
using Peripernalium = inventoryweb.Models.Peripernalium;

namespace inventoryweb.Controllers;

public class DashboardController : Controller
{
    private readonly AppDbContext _context;

    public DashboardController(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        var units = _context.Database.SqlQueryRaw<UnitViewModel>(@"
            select 
                u.id as Id,
                u.tags as Tag,
                m.tag as MonitorTag,
                sm.status as MonitorStatus,
                k.tag as KeyboardTag,
                sk.status as KeyboardStatus,
                mm.tag as MouseTag,
                smm.status as MouseStatus,
                a.tag as AvrTag,
                sa.status as AvrStatus,
                h.tag as HdmiTag,
                sh.status as HdmiStatus,
                l.tag as LanTag,
                sl.status as LanStatus,
                pc.tag as PowercordTag,
                spc.status as PowercordStatus,
                u.status_id as UnitStatus,
                u.room as RoomNo
            from units u
            inner join monitor m on m.id = u.monitor_id
            inner join status sm on sm.id = m.status_id
            inner join keyboard k on k.id = u.keyboard_id
            inner join status sk on sk.id = k.status_id
            inner join mouse mm on mm.id = u.mouse_id
            inner join status smm on smm.id = mm.status_id
            left join peripernalia p on u.peri_id = p.id
            inner join avrs a on p.avr_id = a.id
            inner join status sa on a.status_id = sa.id
            inner join hdmi h on p.hdmi_id = h.id
            inner join status sh on sh.id = h.status_id
            inner join lan l on p.lan_id = l.id
            inner join status sl on l.status_id = sl.id
            inner join powercord pc on p.powercord_id = pc.id
            inner join status spc on pc.status_id = spc.id
        ").ToList();

        return View(units);
    }

    public IActionResult Create()
        {
        var statuses = _context.Statuses.ToList();

        var model = new CreateUnitViewModel
        {
            StatusOptions = new SelectList(statuses, "Id", "Status1")
        };

        return View(model);
    }

    [HttpPost]
    public IActionResult Create(CreateUnitViewModel model)
    {
        using var transaction = _context.Database.BeginTransaction();
        try
        {
            // 1. Create Monitor
            var monitor = new Monitor { Tag = model.MonitorTag, StatusId = model.MonitorStatusId };
            _context.Monitors.Add(monitor);
            _context.SaveChanges();

            // 2. Create Keyboard
            var keyboard = new Keyboard { Tag = model.KeyboardTag, StatusId = model.KeyboardStatusId };
            _context.Keyboards.Add(keyboard);
            _context.SaveChanges();

            // 3. Create Mouse
            var mouse = new Mouse { Tag = model.MouseTag, StatusId = model.MouseStatusId };
            _context.Mice.Add(mouse);
            _context.SaveChanges();

            // 4. Create Peripherals (AVR, HDMI, LAN, Powercord)
            var avr = new Avr { Tag = model.AvrTag, StatusId = model.AvrStatusId };
            _context.Avrs.Add(avr);
            _context.SaveChanges();

            var hdmi = new Hdmi { Tag = model.HdmiTag, StatusId = model.HdmiStatusId };
            _context.Hdmis.Add(hdmi);
            _context.SaveChanges();

            var lan = new Lan { Tag = model.LanTag, StatusId = model.LanStatusId };
            _context.Lans.Add(lan);
            _context.SaveChanges();

            var powercord = new Powercord { Tag = model.PowercordTag, StatusId = model.PowercordStatusId };
            _context.Powercords.Add(powercord);
            _context.SaveChanges();

            // 5. Create Peripernalia linking AVR, HDMI, LAN, Powercord
            var peri = new Peripernalium
            {
                AvrId = avr.Id,
                HdmiId = hdmi.Id,
                LanId = lan.Id,
                PowercordId = powercord.Id
            };
            _context.Peripernalia.Add(peri);
            _context.SaveChanges();

            // 6. Finally create the Unit
            var unit = new Unit
            {
                Tags = model.Tag,
                MonitorId = monitor.Id,
                KeyboardId = keyboard.Id,
                MouseId = mouse.Id,
                PeriId = peri.Id,
                Room = model.RoomNo
            };
            _context.Units.Add(unit);
            _context.SaveChanges();

            transaction.Commit();
            return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            model.StatusOptions = new SelectList(_context.Statuses.ToList(), "Id", "Status1");
            ModelState.AddModelError("", "Something went wrong: " + ex.Message);
            return View(model);
        }
    }

    public IActionResult Edit(int id)
    {
        var unit = _context.Units
            .Include(u => u.Monitor)
            .Include(u => u.Keyboard)
            .Include(u => u.Mouse)
            .Include(u => u.Peri)
                .ThenInclude(p => p!.Avr)
            .Include(u => u.Peri)
                .ThenInclude(p => p!.Hdmi)
            .Include(u => u.Peri)
                .ThenInclude(p => p!.Lan)
            .Include(u => u.Peri)
                .ThenInclude(p => p!.Powercord)
            .FirstOrDefault(u => u.Id == id);

        if (unit == null) return NotFound();

        var model = new EditUnitViewModel
        {
            UnitId = unit.Id,
            Tag = unit.Tags,
            RoomNo = unit.Room,
            UnitStatusId = unit.StatusId,
            MonitorTag = unit.Monitor?.Tag,
            MonitorStatusId = unit.Monitor?.StatusId,
            KeyboardTag = unit.Keyboard?.Tag,
            KeyboardStatusId = unit.Keyboard?.StatusId,
            MouseTag = unit.Mouse?.Tag,
            MouseStatusId = unit.Mouse?.StatusId,
            AvrTag = unit.Peri?.Avr?.Tag,
            AvrStatusId = unit.Peri?.Avr?.StatusId,
            HdmiTag = unit.Peri?.Hdmi?.Tag,
            HdmiStatusId = unit.Peri?.Hdmi?.StatusId,
            LanTag = unit.Peri?.Lan?.Tag,
            LanStatusId = unit.Peri?.Lan?.StatusId,
            PowercordTag = unit.Peri?.Powercord?.Tag,
            PowercordStatusId = unit.Peri?.Powercord?.StatusId,
            StatusOptions = new SelectList(_context.Statuses.ToList(), "Id", "Status1")
        };

        return View(model);
    }

    [HttpPost]
    public IActionResult Edit(EditUnitViewModel model)
    {
        using var transaction = _context.Database.BeginTransaction();
        try
        {
            var unit = _context.Units
                .Include(u => u.Monitor)
                .Include(u => u.Keyboard)
                .Include(u => u.Mouse)
                .Include(u => u.Peri)
                    .ThenInclude(p => p!.Avr)
                .Include(u => u.Peri)
                    .ThenInclude(p => p!.Hdmi)
                .Include(u => u.Peri)
                    .ThenInclude(p => p!.Lan)
                .Include(u => u.Peri)
                    .ThenInclude(p => p!.Powercord)
                .FirstOrDefault(u => u.Id == model.UnitId);

            if (unit == null) return NotFound();

            // Update Monitor
            unit.Monitor!.Tag = model.MonitorTag;
            unit.Monitor.StatusId = model.MonitorStatusId;

            // Update Keyboard
            unit.Keyboard!.Tag = model.KeyboardTag;
            unit.Keyboard.StatusId = model.KeyboardStatusId;

            // Update Mouse
            unit.Mouse!.Tag = model.MouseTag;
            unit.Mouse.StatusId = model.MouseStatusId;

            // Update Peripherals
            unit.Peri!.Avr!.Tag = model.AvrTag;
            unit.Peri.Avr.StatusId = model.AvrStatusId;
            unit.Peri.Hdmi!.Tag = model.HdmiTag;
            unit.Peri.Hdmi.StatusId = model.HdmiStatusId;
            unit.Peri.Lan!.Tag = model.LanTag;
            unit.Peri.Lan.StatusId = model.LanStatusId;
            unit.Peri.Powercord!.Tag = model.PowercordTag;
            unit.Peri.Powercord.StatusId = model.PowercordStatusId;

            // Update Unit
            unit.Tags = model.Tag;
            unit.Room = model.RoomNo;
            unit.StatusId = model.UnitStatusId;

            _context.SaveChanges();
            transaction.Commit();
            return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            model.StatusOptions = new SelectList(_context.Statuses.ToList(), "Id", "Status1");
            ModelState.AddModelError("", "Something went wrong: " + ex.Message);
            return View(model);
        }
    }


    [HttpPost]
    public IActionResult Delete(int id)
    {
        using var transaction = _context.Database.BeginTransaction();
        try
        {
            var unit = _context.Units
                .Include(u => u.Monitor)
                .Include(u => u.Keyboard)
                .Include(u => u.Mouse)
                .Include(u => u.Peri)
                    .ThenInclude(p => p!.Avr)
                .Include(u => u.Peri)
                    .ThenInclude(p => p!.Hdmi)
                .Include(u => u.Peri)
                    .ThenInclude(p => p!.Lan)
                .Include(u => u.Peri)
                    .ThenInclude(p => p!.Powercord)
                .FirstOrDefault(u => u.Id == id);
    
            if (unit == null) return NotFound();
    
            // Delete in reverse order of creation
            var peri = unit.Peri;
    
            _context.Units.Remove(unit);
            _context.SaveChanges();
    
            if (peri != null)
            {
                var avr = peri.Avr;
                var hdmi = peri.Hdmi;
                var lan = peri.Lan;
                var powercord = peri.Powercord;
    
                _context.Peripernalia.Remove(peri);
                _context.SaveChanges();
    
                if (avr != null) _context.Avrs.Remove(avr);
                if (hdmi != null) _context.Hdmis.Remove(hdmi);
                if (lan != null) _context.Lans.Remove(lan);
                if (powercord != null) _context.Powercords.Remove(powercord);
                _context.SaveChanges();
            }
    
            if (unit.Monitor != null) _context.Monitors.Remove(unit.Monitor);
            if (unit.Keyboard != null) _context.Keyboards.Remove(unit.Keyboard);
            if (unit.Mouse != null) _context.Mice.Remove(unit.Mouse);
            _context.SaveChanges();
    
            transaction.Commit();
            return RedirectToAction("Index");
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            TempData["Error"] = "Something went wrong: " + ex.Message;
            return RedirectToAction("Index");
        }
    }
}