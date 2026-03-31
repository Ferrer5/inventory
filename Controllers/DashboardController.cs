using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using inventoryweb.Data;
using inventoryweb.Models.ViewModels;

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
}