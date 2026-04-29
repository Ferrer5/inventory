using Microsoft.AspNetCore.Mvc;
using inventoryweb.Data;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly string? _connStr;

    public InventoryController(AppDbContext context, IConfiguration configuration)
    {
        _context = context;
        _connStr = configuration.GetConnectionString("DefaultConnection");
    }

    [HttpGet("list")]
    public async Task<IActionResult> GetList()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();
    
        var typeNames = new List<(string type, string displayName)>();
        var typesQuery = new MySqlCommand(
            "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE type IS NOT NULL", connection);
        using var typeReader = await typesQuery.ExecuteReaderAsync();
        while (await typeReader.ReadAsync())
            typeNames.Add((typeReader.GetString(0), typeReader.GetString(1)));
        typeReader.Close();
    
        if (typeNames.Count == 0) return Ok(new List<object>());
    
        // Direct FK types in units table
        var directTypes = new HashSet<string> { "monitor", "keyboard", "mouse" };
    
        // Peri types go through peripernalia
        var periTypes = new Dictionary<string, string>
        {
            { "avrs",      "avr_id"       },
            { "lan",       "lan_id"       },
            { "hdmi",      "hdmi_id"      },
            { "powercord", "powercord_id" }
        };
    
        var unionParts = typeNames.Select(t =>
        {
            string unitSubquery;
    
            if (directTypes.Contains(t.type))
            {
                unitSubquery = $"(SELECT id FROM units WHERE {t.type}_id = p.id LIMIT 1)";
            }
            else if (periTypes.TryGetValue(t.type, out var periCol))
            {
                unitSubquery = $"(SELECT u.id FROM units u JOIN peripernalia pr ON u.peri_id = pr.id WHERE pr.{periCol} = p.id LIMIT 1)";
            }
            else
            {
                unitSubquery = "NULL";
            }
    
            return $@"
                SELECT 
                    '{t.displayName}' AS category,
                    '{t.type}'        AS type_key,
                    p.tag,
                    p.serialno        AS serial,
                    s.status          AS status,
                    {unitSubquery}    AS unit_no
                FROM `{t.type}` p
                LEFT JOIN status s ON p.status_id = s.id";
        });
    
        var sql = string.Join(" UNION ALL ", unionParts) + " ORDER BY category";
    
        var cmd = new MySqlCommand(sql, connection);
        var items = new List<object>();
        int index = 1;
    
        using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new
            {
                no       = index++,
                category = reader["category"].ToString(),
                tag      = reader["tag"]?.ToString(),
                serial   = reader["serial"]?.ToString(),
                unit_no  = reader.IsDBNull(reader.GetOrdinal("unit_no")) 
                               ? (int?)null 
                               : Convert.ToInt32(reader["unit_no"]),
                status   = reader["status"]?.ToString()
            });
        }
    
        return Ok(items);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        var query = new MySqlCommand(
            "SELECT id, type, COALESCE(display_name, type) AS display_name FROM type_peri", connection);

        var categories = new List<object>();
        using var reader = await query.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            categories.Add(new
            {
                id           = reader["id"],
                name         = reader["type"].ToString(),      // actual table name for backend
                display_name = reader["display_name"].ToString() // label for frontend
            });
        }

        return Ok(categories);
    }

    [HttpPost("additem")]
    public async Task<IActionResult> AddItem([FromBody] AddItemDto dto)
    {
        using var connection = new MySqlConnection(_connStr);
        await connection.OpenAsync();

        // Validate type exists in type_peri
        var typeCheck = new MySqlCommand(
            "SELECT COUNT(*) FROM type_peri WHERE type = @type", connection);
        typeCheck.Parameters.AddWithValue("@type", dto.Type.ToLower());
        var exists = Convert.ToInt32(await typeCheck.ExecuteScalarAsync());
        if (exists == 0) return BadRequest("Unknown type");

        // Get status id
        var statusCmd = new MySqlCommand(
            "SELECT id FROM status WHERE LOWER(status) = LOWER(@status)", connection);
        statusCmd.Parameters.AddWithValue("@status", dto.Status);
        var statusId = await statusCmd.ExecuteScalarAsync();
        if (statusId == null) return BadRequest("Invalid status");

        // Dynamic insert into the correct peripheral table
        var insertCmd = new MySqlCommand($@"
            INSERT INTO `{dto.Type.ToLower()}` (tag, serialno, status_id) 
            VALUES (@tag, @serial, @statusId)", connection);
        insertCmd.Parameters.AddWithValue("@tag", dto.Tag);
        insertCmd.Parameters.AddWithValue("@serial", string.IsNullOrEmpty(dto.Serial) ? DBNull.Value : dto.Serial);
        insertCmd.Parameters.AddWithValue("@statusId", statusId);

        await insertCmd.ExecuteNonQueryAsync();
        return Ok(new { message = "Item added successfully." });
    }
}

public class AddItemDto
{
    public string Type   { get; set; } = "";
    public string Tag    { get; set; } = "";
    public string? Serial { get; set; }
    public string Status { get; set; } = "";
}