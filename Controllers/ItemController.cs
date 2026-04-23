using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using Microsoft.EntityFrameworkCore;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ItemsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ItemsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /api/items
    [HttpGet]
    public async Task<IActionResult> GetItems()
    {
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