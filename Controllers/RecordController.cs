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

        var dbFilter = filterLower switch
        {
            "pending"  => "borrowed",
            "returned" => "returned",
            "request"  => "requestpending",
            _          => "borrowed"
        };

            var raw = await (from r in _context.Records
                     join b in _context.Borrows on r.Borrowid equals b.Id
                     join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                     join s in _context.Studentinfos on b.Studentid equals s.Studentid into studentJoin
                     from s in studentJoin.DefaultIfEmpty()
                     join item in _context.Borrowlists on b.ItemId equals item.Id into itemJoin
                     from item in itemJoin.DefaultIfEmpty()
                     join yas in _context.Yands on s.Yearandsection ?? 0 equals yas.Id into yasJoin
                     from yas in yasJoin.DefaultIfEmpty()
                     where sts.Sts.ToLower() == dbFilter
                     orderby r.Dateissued descending
                     select new
                     {
                         id           = r.Id,
                         name         = s != null ? s.Studentfname + " " + s.Studentlname : "N/A",
                         id_number    = s != null ? (int?)s.Studentid : null,
                         year_section = yas != null ? yas.Yearandsection : null,
                         issued_item  = item != null ? item.Name : null,
                         quantity     = b.Quantity,
                         released_by  = r.Releasedby,
                         date_issued  = r.Dateissued,
                         date_return  = r.Datereturned,
                         status       = sts.Sts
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
        date_of_return = r.date_return?.ToString("yyyy-MM-dd"),
        year_group     = (int?)r.date_issued?.Year,
        r.status
    });

    return Ok(records);
    }

    // GET: /api/record/counts
    [HttpGet("counts")]
    public async Task<IActionResult> GetCounts()
    {
        var counts = await (from r in _context.Records
                            join b in _context.Borrows on r.Borrowid equals b.Id
                            join sts in _context.Bstatuses on b.Borrowstatus equals sts.Id
                            select sts.Sts.ToLower())
                           .ToListAsync();

        return Ok(new
        {
            pending  = counts.Count(s => s == "borrowed"),
            returned = counts.Count(s => s == "returned"),
            request  = counts.Count(s => s == "requestpending")
        });
    }
}