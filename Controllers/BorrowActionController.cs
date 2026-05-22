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
    private readonly string? _connStr;

    public BorrowActionController(
        AppDbContext context,
        IConfiguration configuration)
    {
        _context = context;
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }

    // ─────────────────────────────
    // HELPERS
    // ─────────────────────────────

    private static string SanitizeTableName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            !System.Text.RegularExpressions.Regex.IsMatch(name, @"^[a-zA-Z0-9_]+$"))
            throw new ArgumentException("Invalid table name.");

        return name;
    }

    // ─────────────────────────────
    // ACTIVITY LOGGER
    // ─────────────────────────────

    private async Task LogActivity(string action, string description)
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        using var cmd = new MySqlCommand(@"
            INSERT INTO activity_log (description, action, time)
            VALUES (@description, @action, NOW())
        ", conn);

        cmd.Parameters.AddWithValue("@description", description);
        cmd.Parameters.AddWithValue("@action", action.ToUpper());

        await cmd.ExecuteNonQueryAsync();
    }

    // GET: /api/borrowaction/{borrowId}/available-items
    [HttpGet("{borrowId}/available-items")]
    public async Task<IActionResult> GetAvailableItems(int borrowId)
    {
        var borrow = await _context.Borrows
            .FirstOrDefaultAsync(b => b.Id == borrowId);

        if (borrow == null)
            return NotFound();

        var borrowList = await _context.Borrowlists
            .FirstOrDefaultAsync(bl => bl.Id == borrow.ItemId);

        if (borrowList == null)
            return NotFound("Borrowlist entry not found.");

        var tableName = SanitizeTableName(borrowList.Name!);

        #pragma warning disable EF1002
        var items = await _context.Database
            .SqlQueryRaw<DynamicItemDto>(
                $"SELECT id, tag FROM `{tableName}` WHERE status_id = 2"
            )
            .ToListAsync();
        #pragma warning restore EF1002

        return Ok(new
        {
            display_name = borrowList.DisplayName,
            table_name = tableName,
            quantity = borrow.Quantity ?? 1,
            items
        });
    }

    // POST: /api/borrowaction/{borrowId}/accept-request
    [HttpPost("{borrowId}/accept-request")]
    public async Task<IActionResult> AcceptRequest(
        int borrowId,
        [FromBody] AcceptRequestDto dto)
    {
        var borrow = await _context.Borrows
            .FirstOrDefaultAsync(b => b.Id == borrowId);

        if (borrow == null)
            return NotFound();

        var borrowList = await _context.Borrowlists
            .FirstOrDefaultAsync(bl => bl.Id == borrow.ItemId);

        if (borrowList == null)
            return NotFound("Borrowlist entry not found.");

        var tableName = SanitizeTableName(borrowList.Name!);

        if (dto.ItemIds == null || dto.ItemIds.Count == 0)
            return BadRequest("No items selected.");

        // Mark items as borrowed
        #pragma warning disable EF1002
        foreach (var itemId in dto.ItemIds)
        {
            await _context.Database.ExecuteSqlRawAsync(
                $"UPDATE `{tableName}` SET status_id = 4 WHERE id = @itemId",
                new MySqlParameter("@itemId", itemId)
            );
        }
        #pragma warning restore EF1002

        borrow.RecordId = borrowId;

        await _context.SaveChangesAsync();

        var record = new Record
        {
            Borrowid = borrowId,
            Dateissued = DateTime.Now,
            Releasedby = dto.ReleasedBy
        };

        _context.Records.Add(record);
        await _context.SaveChangesAsync();

        foreach (var itemId in dto.ItemIds)
        {
            _context.RecordItems.Add(new RecordItem
            {
                RecordId = record.Id,
                TableName = tableName,
                ItemId = itemId
            });
        }

        borrow.Quantity = dto.ItemIds.Count;
        borrow.Duedate = dto.DueDate;
        borrow.Borrowstatus = 6;
        borrow.RecordId = record.Id;

        await _context.SaveChangesAsync();

        // LOG
        await LogActivity(
            "APPROVE",
            $"Borrow request #{borrowId} approved and released"
        );

        return Ok();
    }

    // POST: /api/borrowaction/{recordId}/accept-return
    [HttpPost("{recordId}/accept-return")]
    public async Task<IActionResult> AcceptReturn(int recordId)
    {
        var record = await _context.Records
            .Include(r => r.Borrow)
            .FirstOrDefaultAsync(r => r.Id == recordId);

        if (record == null)
            return NotFound();

        var borrowId = record.Borrow!.Id;

        var recordItems = await _context.RecordItems
            .Where(ri => ri.RecordId == borrowId)
            .ToListAsync();

        foreach (var ri in recordItems)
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

        if (returnedStatus == null)
            return StatusCode(500, "Status 'returned' not found.");

        record.Borrow!.Borrowstatus = returnedStatus.Id;
        record.Datereturned = DateTime.Today;

        await _context.SaveChangesAsync();

        // LOG
        await LogActivity(
            "RETURN",
            $"Borrow record #{recordId} returned successfully"
        );

        return Ok();
    }

    // POST: /api/borrowaction/{recordId}/release
    [HttpPost("{recordId}/release")]
    public async Task<IActionResult> Release(int recordId)
    {
        var record = await _context.Records
            .Include(r => r.Borrow)
            .FirstOrDefaultAsync(r => r.Id == recordId);

        if (record == null)
            return NotFound();

        var borrowId = record.Borrow!.Id;

        var recordItems = await _context.RecordItems
            .Where(ri => ri.RecordId == borrowId)
            .ToListAsync();

        foreach (var ri in recordItems)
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

        if (borrowedStatus == null)
            return StatusCode(500, "Status 'borrowed' not found.");

        record.Borrow!.Borrowstatus = borrowedStatus.Id;

        await _context.SaveChangesAsync();

        // LOG
        await LogActivity(
            "RELEASE",
            $"Borrow record #{recordId} released"
        );

        return Ok();
    }

    // POST: /api/borrowaction/{recordId}/cancel-claim
    [HttpPost("{recordId}/cancel-claim")]
    public async Task<IActionResult> CancelClaim(int recordId)
    {
        var record = await _context.Records
            .Include(r => r.Borrow)
            .FirstOrDefaultAsync(r => r.Id == recordId);

        if (record == null)
            return NotFound();

        var borrowId = record.Borrow!.Id;

        var recordItems = await _context.RecordItems
            .Where(ri => ri.RecordId == borrowId)
            .ToListAsync();

        foreach (var ri in recordItems)
        {
            #pragma warning disable EF1002
            var tableName = SanitizeTableName(ri.TableName);

            await _context.Database.ExecuteSqlRawAsync(
                $"UPDATE `{tableName}` SET status_id = 2 WHERE id = @itemId",
                new MySqlParameter("@itemId", ri.ItemId)
            );
            #pragma warning restore EF1002
        }

        var reservedStatus = await _context.Bstatuses
            .FirstOrDefaultAsync(s => s.Sts.ToLower() == "reserved");

        if (reservedStatus == null)
            return StatusCode(500, "Status 'reserved' not found.");

        record.Borrow!.Borrowstatus = reservedStatus.Id;
        record.Borrow!.RecordId = null;

        _context.RecordItems.RemoveRange(recordItems);
        _context.Records.Remove(record);

        await _context.SaveChangesAsync();

        // LOG
        await LogActivity(
            "CANCEL",
            $"Claim for borrow record #{recordId} was cancelled"
        );

        return Ok();
    }

    // POST: /api/borrowaction/{borrowId}/decline-request
    [HttpPost("{borrowId}/decline-request")]
    public async Task<IActionResult> DeclineRequest(int borrowId)
    {
        var borrow = await _context.Borrows
            .FirstOrDefaultAsync(b => b.Id == borrowId);

        if (borrow == null)
            return NotFound();

        _context.Borrows.Remove(borrow);

        await _context.SaveChangesAsync();

        // LOG
        await LogActivity(
            "DELETE",
            $"Borrow request #{borrowId} was declined/deleted"
        );

        return Ok();
    }

    // POST: /api/borrowaction/{recordId}/mark-lost
    [HttpPost("{recordId}/mark-lost")]
    public async Task<IActionResult> MarkLost(int recordId)
    {
        var record = await _context.Records
            .Include(r => r.Borrow)
            .FirstOrDefaultAsync(r => r.Id == recordId);

        if (record == null)
            return NotFound();

        var borrowId = record.Borrow!.Id;

        var recordItems = await _context.RecordItems
            .Where(ri => ri.RecordId == borrowId)
            .ToListAsync();

        // Set item status to Lost (status_id = 6)
        foreach (var ri in recordItems)
        {
            #pragma warning disable EF1002
            var tableName = SanitizeTableName(ri.TableName);

            await _context.Database.ExecuteSqlRawAsync(
                $"UPDATE `{tableName}` SET status_id = 6 WHERE id = @itemId",
                new MySqlParameter("@itemId", ri.ItemId)
            );
            #pragma warning restore EF1002
        }

        // Set borrow status to Lost (bstatus id = 7)
        record.Borrow!.Borrowstatus = 7;
        record.Datereturned = DateTime.Today;

        await _context.SaveChangesAsync();

        // LOG
        await LogActivity(
            "LOST",
            $"Borrow record #{recordId} marked as lost"
        );

        return Ok();
    }

    // POST: /api/borrowaction/{recordId}/mark-damaged
    [HttpPost("{recordId}/mark-damaged")]
    public async Task<IActionResult> MarkDamaged(int recordId)
    {
        var record = await _context.Records
            .Include(r => r.Borrow)
            .FirstOrDefaultAsync(r => r.Id == recordId);

        if (record == null)
            return NotFound();

        var borrowId = record.Borrow!.Id;

        var recordItems = await _context.RecordItems
            .Where(ri => ri.RecordId == borrowId)
            .ToListAsync();

        // Set item status to Defect (status_id = 3)
        foreach (var ri in recordItems)
        {
            #pragma warning disable EF1002
            var tableName = SanitizeTableName(ri.TableName);

            await _context.Database.ExecuteSqlRawAsync(
                $"UPDATE `{tableName}` SET status_id = 3 WHERE id = @itemId",
                new MySqlParameter("@itemId", ri.ItemId)
            );
            #pragma warning restore EF1002
        }

        // Set borrow status to Damaged (bstatus id = 9)
        record.Borrow!.Borrowstatus = 9;
        record.Datereturned = DateTime.Today;

        await _context.SaveChangesAsync();

        // LOG
        await LogActivity(
            "DAMAGED",
            $"Borrow record #{recordId} marked as damaged"
        );

        return Ok();
    }

    // POST: /api/borrowaction/{recordId}/resolve
    [HttpPost("{recordId}/resolve")]
    public async Task<IActionResult> Resolve(int recordId)
    {
        var record = await _context.Records
            .Include(r => r.Borrow)
            .FirstOrDefaultAsync(r => r.Id == recordId);

        if (record == null)
            return NotFound();

        // Set borrow status to Resolved (bstatus id = 8)
        record.Borrow!.Borrowstatus = 8;
        record.Datereturned = DateTime.Today;

        await _context.SaveChangesAsync();

        // LOG
        await LogActivity(
            "RESOLVE",
            $"Borrow record #{recordId} resolved"
        );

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
    public DateTime? DueDate { get; set; }
}