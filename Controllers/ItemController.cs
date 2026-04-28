using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ItemsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly string? _connStr;

    public ItemsController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }

    private async Task SyncBorrowList(MySqlConnection connection)
    {
        var syncQuery = new MySqlCommand(@"
            UPDATE borrowlist bl
            JOIN (
                SELECT 'monitor'   AS type, COUNT(*) AS cnt FROM monitor   JOIN status ON monitor.status_id   = status.id WHERE status.status = 'inactive'
                UNION ALL
                SELECT 'keyboard'  AS type, COUNT(*) AS cnt FROM keyboard  JOIN status ON keyboard.status_id  = status.id WHERE status.status = 'inactive'
                UNION ALL
                SELECT 'mouse'     AS type, COUNT(*) AS cnt FROM mouse     JOIN status ON mouse.status_id     = status.id WHERE status.status = 'inactive'
                UNION ALL
                SELECT 'avrs'      AS type, COUNT(*) AS cnt FROM avrs      JOIN status ON avrs.status_id      = status.id WHERE status.status = 'inactive'
                UNION ALL
                SELECT 'lan'       AS type, COUNT(*) AS cnt FROM lan       JOIN status ON lan.status_id       = status.id WHERE status.status = 'inactive'
                UNION ALL
                SELECT 'hdmi'      AS type, COUNT(*) AS cnt FROM hdmi      JOIN status ON hdmi.status_id      = status.id WHERE status.status = 'inactive'
                UNION ALL
                SELECT 'powercord' AS type, COUNT(*) AS cnt FROM powercord JOIN status ON powercord.status_id = status.id WHERE status.status = 'inactive'
            ) AS counts ON bl.name = counts.type
            SET bl.quantity = counts.cnt", connection);

        await syncQuery.ExecuteNonQueryAsync();
    }

    [HttpGet]
    public async Task<IActionResult> GetItems()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();
        await SyncBorrowList(connection);

        var items = await _context.Borrowlists
            .Select(i => new
            {
                id        = i.Id,
                name      = i.Name,
                stock     = i.Quantity ?? 0,
                image_url = i.Pic != null
                    ? $"data:image/png;base64,{Convert.ToBase64String(i.Pic)}"
                    : null
            })
            .OrderBy(i => i.name)
            .ToListAsync();

        return Ok(items);
    }
}