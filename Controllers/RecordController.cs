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

    // GET: /api/record/list?filter=pending|returned|request
    [HttpGet("list")]
    public async Task<IActionResult> GetList([FromQuery] string filter = "pending")
    {
        var filterLower = filter.ToLower();

        // ── REQUEST tab: query borrow directly (no record row exists yet) ──────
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
                             where sts.Sts.ToLower() == "requestpending"
                             orderby b.Datecreated descending
                             select new
                             {
                                 id           = b.Id,   // <-- borrow.id, used by handleAcceptRequest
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
                year_group     = (int?)r.date_created.Year,
                status         = "requestpending"
            });

            return Ok(records);
        }

        // ── PENDING / RETURNED tabs: query from record (record row exists) ─────
        var dbFilter = filterLower == "returned" ? "returned" : "borrowed";

        var rawRecords = await (from r in _context.Records
                         join b in _context.Borrows on r.Borrowid equals b.Id
                         join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                         join s in _context.Studentinfos on b.Studentid equals s.Studentid into studentJoin
                         from s in studentJoin.DefaultIfEmpty()
                         join item in _context.Borrowlists on b.ItemId equals item.Id into itemJoin
                         from item in itemJoin.DefaultIfEmpty()
                         join yas in _context.Yands on (s != null ? s.Yearandsection ?? 0 : 0) equals yas.Id into yasJoin
                         from yas in yasJoin.DefaultIfEmpty()
                         where sts.Sts.ToLower() == dbFilter
                         orderby r.Dateissued descending
                         select new
                         {
                             id           = r.Id,   // <-- record.id, used by handleAcceptReturn
                             name         = s != null ? s.Studentfname + " " + s.Studentlname : "N/A",
                             id_number    = s != null ? (int?)s.Studentid : null,
                             year_section = yas != null ? yas.Yearandsection : null,
                             issued_item  = item != null ? item.DisplayName ?? item.Name : null,
                             quantity     = b.Quantity,
                             released_by  = r.Releasedby,
                             date_issued  = r.Dateissued,
                             date_return  = r.Datereturned,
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
            year_group     = (int?)r.date_issued?.Year,
            r.status
        });

        return Ok(result);
    }

    [HttpGet("counts")]
    public async Task<IActionResult> GetCounts()
    {
        // pending + returned come from record (already processed)
        var recordCounts = await (from r in _context.Records
                                  join b in _context.Borrows on r.Borrowid equals b.Id
                                  join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                                  select sts.Sts.ToLower())
                                 .ToListAsync();

        // requests come from borrow directly
        var requestCount = await (from b in _context.Borrows
                                  join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                                  where sts.Sts.ToLower() == "requestpending"
                                  select b.Id)
                                 .CountAsync();

        return Ok(new
        {
            pending  = recordCounts.Count(s => s == "borrowed"),
            returned = recordCounts.Count(s => s == "returned"),
            request  = requestCount
        });
    }
}