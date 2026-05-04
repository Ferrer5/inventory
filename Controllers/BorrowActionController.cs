using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using Microsoft.EntityFrameworkCore;
using inventoryweb.Models;
using MySqlConnector;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BorrowActionController : ControllerBase
{
    private readonly AppDbContext _context;

    public BorrowActionController(AppDbContext context)
    {
        _context = context;
    }

    private static string SanitizeTableName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            !System.Text.RegularExpressions.Regex.IsMatch(name, @"^[a-zA-Z0-9_]+$"))
            throw new ArgumentException("Invalid table name.");
        return name;
    }

    // GET: /api/borrowaction/{borrowId}/available-items
    [HttpGet("{borrowId}/available-items")]
    public async Task<IActionResult> GetAvailableItems(int borrowId)
    {
        var borrow = await _context.Borrows
            .FirstOrDefaultAsync(b => b.Id == borrowId);
        if (borrow == null) return NotFound();

        var borrowList = await _context.Borrowlists
            .FirstOrDefaultAsync(bl => bl.Id == borrow.ItemId);
        if (borrowList == null) return NotFound("Borrowlist entry not found.");

        var tableName = SanitizeTableName(borrowList.Name!);

        #pragma warning disable EF1002
        var items = await _context.Database
            .SqlQueryRaw<DynamicItemDto>(
                $"SELECT id, tag FROM `{tableName}` WHERE status_id = 2"
            )
            .ToListAsync();
        #pragma warning restore EF1002

        return Ok(new {
            display_name = borrowList.DisplayName,
            table_name   = tableName,
            quantity     = borrow.Quantity ?? 1,
            items
        });
    }

    // POST: /api/borrowaction/{borrowId}/accept-request
    [HttpPost("{borrowId}/accept-request")]
    public async Task<IActionResult> AcceptRequest(int borrowId, [FromBody] AcceptRequestDto dto)
    {
        var borrow = await _context.Borrows
            .FirstOrDefaultAsync(b => b.Id == borrowId);
        if (borrow == null) return NotFound();

        var borrowList = await _context.Borrowlists
            .FirstOrDefaultAsync(bl => bl.Id == borrow.ItemId);
        if (borrowList == null) return NotFound("Borrowlist entry not found.");

        var tableName = SanitizeTableName(borrowList.Name!);

        if (dto.ItemIds == null || dto.ItemIds.Count == 0)
            return BadRequest("No items selected.");

        // Mark each selected tag as borrowed (status_id = 4)
        #pragma warning disable EF1002
        foreach (var itemId in dto.ItemIds)
        {
            await _context.Database.ExecuteSqlRawAsync(
                $"UPDATE `{tableName}` SET status_id = 6 WHERE id = @itemId",
                new MySqlParameter("@itemId", itemId)
            );
        }
        #pragma warning restore EF1002

        // Create record row
        var record = new Record
        {
            Borrowid   = borrowId,
            Dateissued = DateTime.Now,
            Releasedby = dto.ReleasedBy
        };
        _context.Records.Add(record);
        await _context.SaveChangesAsync(); // save to get record.Id

        // Create record_items rows
        foreach (var itemId in dto.ItemIds)
        {
            _context.RecordItems.Add(new RecordItem
            {
                RecordId  = (int)record.Id,
                TableName = tableName,
                ItemId    = itemId
            });
        }

        // Update actual quantity to how many tags were accepted
        borrow.Quantity = dto.ItemIds.Count;

        // Update borrow status → borrowed
        var borrowedStatus = await _context.Bstatuses
            .FirstOrDefaultAsync(s => s.Sts.ToLower() == "tobeclaimed");
        if (borrowedStatus == null) return StatusCode(500, "Status 'borrowed' not found.");

        borrow.Borrowstatus = borrowedStatus.Id;

        await _context.SaveChangesAsync();
        return Ok();
    }

    // POST: /api/borrowaction/{recordId}/accept-return
    [HttpPost("{recordId}/accept-return")]
    public async Task<IActionResult> AcceptReturn(int recordId)
    {
        var record = await _context.Records
            .Include(r => r.Borrow)
            .Include(r => r.RecordItems)
            .FirstOrDefaultAsync(r => r.Id == recordId);
        if (record == null) return NotFound();

        // Revert each tag back to available (status_id = 2)
        foreach (var ri in record.RecordItems)
        {
            #pragma warning disable EF1002
            var tableName = SanitizeTableName(ri.TableName);
            await _context.Database.ExecuteSqlRawAsync(
                $"UPDATE `{tableName}` SET status_id = 2 WHERE id = @itemId",
                new MySqlParameter("@itemId", ri.ItemId)
            );
            #pragma warning restore EF1002
        }

        var returnedStatus = await _context.Bstatuses
            .FirstOrDefaultAsync(s => s.Sts.ToLower() == "returned");
        if (returnedStatus == null) return StatusCode(500, "Status 'returned' not found.");

        record.Borrow!.Borrowstatus = returnedStatus.Id;
        record.Datereturned = DateTime.Today;

        await _context.SaveChangesAsync();
        return Ok();
    }

    // POST: /api/borrowaction/{recordId}/release
    [HttpPost("{recordId}/release")]
    public async Task<IActionResult> Release(int recordId)
    {
        var record = await _context.Records
            .Include(r => r.Borrow)
            .Include(r => r.RecordItems)
            .FirstOrDefaultAsync(r => r.Id == recordId);    
        if (record == null) return NotFound();

        // Mark each tag as borrowed (status_id = 4)
        foreach (var ri in record.RecordItems)
        {
            #pragma warning disable EF1002
            var tableName = SanitizeTableName(ri.TableName);
            await _context.Database.ExecuteSqlRawAsync(
                $"UPDATE `{tableName}` SET status_id = 4 WHERE id = @itemId",
                new MySqlParameter("@itemId", ri.ItemId)
            );
            #pragma warning restore EF1002
        }

        var borrowedStatus = await _context.Bstatuses
            .FirstOrDefaultAsync(s => s.Sts.ToLower() == "borrowed");
        if (borrowedStatus == null) return StatusCode(500, "Status 'borrowed' not found.");

        record.Borrow!.Borrowstatus = borrowedStatus.Id;

        await _context.SaveChangesAsync();
        return Ok();
    }
}

public class DynamicItemDto
{
    public int Id { get; set; }
    public string? Tag { get; set; }
}

public class AcceptRequestDto
{
    public List<int> ItemIds { get; set; } = new();
    public string? ReleasedBy { get; set; }
}