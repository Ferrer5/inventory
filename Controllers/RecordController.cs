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

    // ─── Tag helper ──────────────────────────────────────────────────────────

    private class TagRow
    {
        public int BorrowId { get; set; }
        public string? Tag { get; set; }
    }

    private async Task<Dictionary<int, List<string>>> GetTagsForBorrowIds(IEnumerable<int> borrowIds)
    {
        var ids = borrowIds.ToList();
        if (ids.Count == 0) return new Dictionary<int, List<string>>();

        var idList = string.Join(",", ids);
        #pragma warning disable EF1002
        var tableNames = await _context.Database
            .SqlQueryRaw<string>($@"
                SELECT DISTINCT ri.table_name
                FROM record_items ri
                JOIN record r ON r.id = ri.record_id
                JOIN borrow b ON b.id = r.borrowid
                WHERE b.id IN ({idList})
                  AND ri.table_name IS NOT NULL
            ")
            .ToListAsync();
        #pragma warning restore EF1002
        if (tableNames.Count == 0) return new Dictionary<int, List<string>>();

        var existingTables = await _context.Database
            .SqlQueryRaw<string>(@"
                SELECT TABLE_NAME
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE()
                  AND COLUMN_NAME = 'tag'
            ")
            .ToListAsync();

        var validTables = tableNames
            .Where(t => existingTables.Contains(t, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (validTables.Count == 0) return new Dictionary<int, List<string>>();

        var coalesce = "COALESCE(" + string.Join(",\n", validTables.Select(t =>
            $"CASE WHEN ri.table_name = '{t}' THEN (SELECT tbl.tag FROM `{t}` tbl WHERE tbl.id = ri.item_id LIMIT 1) END"
        )) + ")";
        #pragma warning disable EF1002
        var rows = await _context.Database
            .SqlQueryRaw<TagRow>($@"
                SELECT b.id AS BorrowId, {coalesce} AS Tag
                FROM borrow b
                JOIN record rec ON rec.borrowid = b.id
                JOIN record_items ri ON ri.record_id = rec.id
                WHERE b.id IN ({idList})
            ")
            .ToListAsync();
        #pragma warning restore EF1002
        return rows
            .Where(r => r.Tag != null)
            .GroupBy(r => r.BorrowId)
            .ToDictionary(g => g.Key, g => g.Select(r => r.Tag!).ToList());
    }

    // ─── GET /api/record/list ────────────────────────────────────────────────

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
                status         = "reserved",
                tags           = new List<string>()   // no tags for request tab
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
                                 borrow_id    = b.Id,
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

            var tagsMap = await GetTagsForBorrowIds(raw.Select(r => r.borrow_id).Distinct());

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
                status         = "tobeclaimed",
                tags           = tagsMap.TryGetValue(r.borrow_id, out var t) ? t : new List<string>()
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
                                 borrow_id    = b.Id,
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

            var tagsMap = await GetTagsForBorrowIds(raw.Select(r => r.borrow_id).Distinct());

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
                status         = "borrowed",
                tags           = tagsMap.TryGetValue(r.borrow_id, out var t) ? t : new List<string>()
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
                                       borrow_id    = b.Id,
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

            var tagsMap = await GetTagsForBorrowIds(rawDefect.Select(r => r.borrow_id).Distinct());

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
                r.status,
                tags           = tagsMap.TryGetValue(r.borrow_id, out var t) ? t : new List<string>()
            });

            return Ok(defectResult);
        }

        // ── RETURNED / RESOLVED + PENDING RETURN tabs ─────────────────────────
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
                                    borrow_id    = b.Id,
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

        var tagsMapFinal = await GetTagsForBorrowIds(rawRecords.Select(r => r.borrow_id).Distinct());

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
            r.status,
            tags           = tagsMapFinal.TryGetValue(r.borrow_id, out var t) ? t : new List<string>()
        });

        return Ok(result);
    }

    // ─── GET /api/record/counts ──────────────────────────────────────────────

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