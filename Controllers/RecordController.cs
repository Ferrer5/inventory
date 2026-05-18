using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using Microsoft.EntityFrameworkCore;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecordController : ControllerBase
{
    private readonly AppDbContext _context;

    public RecordController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetList([FromQuery] string filter = "pending")
    {
        var filterLower = filter.ToLower();

        // ── REQUEST tab ───────────────────────────────────────────────────────
        if (filterLower == "request")
        {
            var raw = await (from b in _context.Borrows
                             join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                             join s in _context.Studentinfos on b.Studentid equals s.Studentid into studentJoin
                             from s in studentJoin.DefaultIfEmpty()
                             join item in _context.Borrowlists on b.ItemId equals item.Id into itemJoin
                             from item in itemJoin.DefaultIfEmpty()
                             join yas in _context.Yands on (s != null ? s.Yearandsection ?? 0 : 0) equals yas.Id into yasJoin
                             from yas in yasJoin.DefaultIfEmpty()
                             where sts.Sts.ToLower() == "reserved"
                             orderby b.Datecreated descending
                             select new
                             {
                                 id           = b.Id,
                                 name         = s != null ? s.Studentfname + " " + s.Studentlname : "N/A",
                                 id_number    = s != null ? (int?)s.Studentid : null,
                                 year_section = yas != null ? yas.Yearandsection : null,
                                 issued_item  = item != null ? item.DisplayName ?? item.Name : null,
                                 quantity     = b.Quantity,
                                 date_created = b.Datecreated
                             })
                            .AsNoTracking()
                            .ToListAsync();

            var records = raw.Select(r => new
            {
                r.id,
                r.name,
                r.id_number,
                r.year_section,
                r.issued_item,
                r.quantity,
                released_by    = (string?)null,
                date_issued    = (string?)null,
                date_of_return = (string?)null,
                due_date       = (string?)null,
                date_created   = r.date_created.ToString("yyyy-MM-dd"),
                year_group     = (int?)r.date_created.Year,
                status         = "reserved"
            });

            return Ok(records);
        }

        // ── TO BE CLAIMED tab ─────────────────────────────────────────────────
        if (filterLower == "tobeclaimed")
        {
            var raw = await (from b in _context.Borrows
                             join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                             join r in _context.Records on b.Id equals r.Borrowid
                             join s in _context.Studentinfos on b.Studentid equals s.Studentid into studentJoin
                             from s in studentJoin.DefaultIfEmpty()
                             join item in _context.Borrowlists on b.ItemId equals item.Id into itemJoin
                             from item in itemJoin.DefaultIfEmpty()
                             join yas in _context.Yands on (s != null ? s.Yearandsection ?? 0 : 0) equals yas.Id into yasJoin
                             from yas in yasJoin.DefaultIfEmpty()
                             where sts.Sts.ToLower() == "tobeclaimed"
                             orderby r.Dateissued descending
                             select new
                             {
                                 id           = r.Id,
                                 name         = s != null ? s.Studentfname + " " + s.Studentlname : "N/A",
                                 id_number    = s != null ? (int?)s.Studentid : null,
                                 year_section = yas != null ? yas.Yearandsection : null,
                                 issued_item  = item != null ? item.DisplayName ?? item.Name : null,
                                 quantity     = b.Quantity,
                                 released_by  = r.Releasedby,
                                 date_issued  = r.Dateissued,
                                 due_date     = b.Duedate
                             })
                            .AsNoTracking()
                            .ToListAsync();

            var records = raw.Select(r => new
            {
                r.id,
                r.name,
                r.id_number,
                r.year_section,
                r.issued_item,
                r.quantity,
                r.released_by,
                date_issued    = r.date_issued?.ToString("yyyy-MM-dd"),
                date_of_return = (string?)null,
                due_date       = r.due_date?.ToString("yyyy-MM-dd"),
                date_created   = (string?)null,
                year_group     = (int?)r.date_issued?.Year,
                status         = "tobeclaimed"
            });

            return Ok(records);
        }

        // ── BORROWED tab ──────────────────────────────────────────────────────
        if (filterLower == "borrowed")
        {
            var raw = await (from b in _context.Borrows
                             join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                             join r in _context.Records on b.Id equals r.Borrowid
                             join s in _context.Studentinfos on b.Studentid equals s.Studentid into studentJoin
                             from s in studentJoin.DefaultIfEmpty()
                             join item in _context.Borrowlists on b.ItemId equals item.Id into itemJoin
                             from item in itemJoin.DefaultIfEmpty()
                             join yas in _context.Yands on (s != null ? s.Yearandsection ?? 0 : 0) equals yas.Id into yasJoin
                             from yas in yasJoin.DefaultIfEmpty()
                             where sts.Sts.ToLower() == "borrowed"
                             orderby r.Dateissued descending
                             select new
                             {
                                 id           = r.Id,
                                 name         = s != null ? s.Studentfname + " " + s.Studentlname : "N/A",
                                 id_number    = s != null ? (int?)s.Studentid : null,
                                 year_section = yas != null ? yas.Yearandsection : null,
                                 issued_item  = item != null ? item.DisplayName ?? item.Name : null,
                                 quantity     = b.Quantity,
                                 released_by  = r.Releasedby,
                                 date_issued  = r.Dateissued,
                                 due_date     = b.Duedate
                             })
                            .AsNoTracking()
                            .ToListAsync();

            var records = raw.Select(r => new
            {
                r.id,
                r.name,
                r.id_number,
                r.year_section,
                r.issued_item,
                r.quantity,
                r.released_by,
                date_issued    = r.date_issued?.ToString("yyyy-MM-dd"),
                date_of_return = (string?)null,
                due_date       = r.due_date?.ToString("yyyy-MM-dd"),
                date_created   = (string?)null,
                year_group     = (int?)r.date_issued?.Year,
                status         = "borrowed"
            });

            return Ok(records);
        }

        // ── LOST / DAMAGED (DEFECT) tab ───────────────────────────────────────
        if (filterLower == "defect")
        {
            var rawDefect = await (from r in _context.Records
                                   join b in _context.Borrows on r.Borrowid equals b.Id
                                   join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                                   join s in _context.Studentinfos on b.Studentid equals s.Studentid into studentJoin
                                   from s in studentJoin.DefaultIfEmpty()
                                   join item in _context.Borrowlists on b.ItemId equals item.Id into itemJoin
                                   from item in itemJoin.DefaultIfEmpty()
                                   join yas in _context.Yands on (s != null ? s.Yearandsection ?? 0 : 0) equals yas.Id into yasJoin
                                   from yas in yasJoin.DefaultIfEmpty()
                                   where sts.Sts.ToLower() == "lost" || sts.Sts.ToLower() == "damaged"
                                   orderby r.Dateissued descending
                                   select new
                                   {
                                       id           = r.Id,
                                       name         = s != null ? s.Studentfname + " " + s.Studentlname : "N/A",
                                       id_number    = s != null ? (int?)s.Studentid : null,
                                       year_section = yas != null ? yas.Yearandsection : null,
                                       issued_item  = item != null ? item.DisplayName ?? item.Name : null,
                                       quantity     = b.Quantity,
                                       released_by  = r.Releasedby,
                                       date_issued  = r.Dateissued,
                                       due_date     = b.Duedate,
                                       status       = sts.Sts
                                   })
                                  .AsNoTracking()
                                  .ToListAsync();

            var defectResult = rawDefect.Select(r => new
            {
                r.id,
                r.name,
                r.id_number,
                r.year_section,
                r.issued_item,
                r.quantity,
                r.released_by,
                date_issued    = r.date_issued?.ToString("yyyy-MM-dd"),
                date_of_return = (string?)null,
                due_date       = r.due_date?.ToString("yyyy-MM-dd"),
                date_created   = (string?)null,
                year_group     = (int?)r.date_issued?.Year,
                r.status
            });

            return Ok(defectResult);
        }

        // ── RETURNED / RESOLVED tab + PENDING RETURN tab ──────────────────────
        var rawRecords = await (from r in _context.Records
                         join b in _context.Borrows on r.Borrowid equals b.Id
                         join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                         join s in _context.Studentinfos on b.Studentid equals s.Studentid into studentJoin
                         from s in studentJoin.DefaultIfEmpty()
                         join item in _context.Borrowlists on b.ItemId equals item.Id into itemJoin
                         from item in itemJoin.DefaultIfEmpty()
                         join yas in _context.Yands on (s != null ? s.Yearandsection ?? 0 : 0) equals yas.Id into yasJoin
                         from yas in yasJoin.DefaultIfEmpty()
                         where filterLower == "returned"
                               ? (sts.Sts.ToLower() == "returned" || sts.Sts.ToLower() == "resolved")
                               : (sts.Sts.ToLower() == "returnpending")
                         orderby r.Dateissued descending
                         select new
                         {
                             id           = r.Id,
                             name         = s != null ? s.Studentfname + " " + s.Studentlname : "N/A",
                             id_number    = s != null ? (int?)s.Studentid : null,
                             year_section = yas != null ? yas.Yearandsection : null,
                             issued_item  = item != null ? item.DisplayName ?? item.Name : null,
                             quantity     = b.Quantity,
                             released_by  = r.Releasedby,
                             date_issued  = r.Dateissued,
                             date_return  = r.Datereturned,
                             due_date     = b.Duedate,
                             status       = sts.Sts
                         })
                        .AsNoTracking()
                        .ToListAsync();

        var result = rawRecords.Select(r => new
        {
            r.id,
            r.name,
            r.id_number,
            r.year_section,
            r.issued_item,
            r.quantity,
            r.released_by,
            date_issued    = r.date_issued?.ToString("yyyy-MM-dd"),
            date_of_return = r.date_return?.ToString("yyyy-MM-dd"),
            due_date       = r.due_date?.ToString("yyyy-MM-dd"),
            date_created   = (string?)null,
            year_group     = (int?)r.date_issued?.Year,
            r.status
        });

        return Ok(result);
    }

    [HttpGet("counts")]
    public async Task<IActionResult> GetCounts()
    {
        var recordCounts = await (from r in _context.Records
                                  join b in _context.Borrows on r.Borrowid equals b.Id
                                  join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                                  select sts.Sts.ToLower())
                                 .ToListAsync();

        var requestCount = await (from b in _context.Borrows
                                  join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                                  where sts.Sts.ToLower() == "reserved"
                                  select b.Id)
                                 .CountAsync();

        return Ok(new
        {
            request     = requestCount,
            tobeclaimed = recordCounts.Count(s => s == "tobeclaimed"),
            borrowed    = recordCounts.Count(s => s == "borrowed"),
            pending     = recordCounts.Count(s => s == "returnpending"),
            returned    = recordCounts.Count(s => s == "returned" || s == "resolved"),
            defect      = recordCounts.Count(s => s == "lost" || s == "damaged")
        });
    }
}