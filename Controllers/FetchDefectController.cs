using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace inventoryweb.Controllers
{
    [Route("Defect")]
    public class FetchDefectController : Controller
    {
        private readonly string _connectionString;

        public FetchDefectController(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        }

        [HttpGet("defect-report")]
        public async Task<IActionResult> GetDefectReport()
        {
            static string EscapeIdentifier(string value) => value.Replace("`", "``");
            static string EscapeSqlString(string value) => value.Replace("'", "''");
            static IEnumerable<string> FkCandidates(string type)
            {
                yield return $"{type}_id";
                if (type.EndsWith("s", StringComparison.OrdinalIgnoreCase) && type.Length > 1)
                    yield return $"{type[..^1]}_id";
            }

            using var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();

            // 1. Fetch all defect_info rows
            var defects = new List<(int id, DateTime date, string text, string type, int itemId)>();
            using (var cmd = new MySqlCommand(
                "SELECT id, date, text, type, itemid FROM defective_info ORDER BY date DESC", connection))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                    defects.Add((
                        Convert.ToInt32(reader["id"]),
                        Convert.ToDateTime(reader["date"]),
                        reader["text"]?.ToString() ?? "",
                        reader["type"]?.ToString() ?? "",
                        Convert.ToInt32(reader["itemid"])
                    ));
            }

            if (defects.Count == 0) return Ok(new List<object>());

            // 2. Fetch display names from type_peri
            var displayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = new MySqlCommand(
                "SELECT type, COALESCE(display_name, type) FROM type_peri WHERE type IS NOT NULL", connection))
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                    displayNames[reader.GetString(0)] = reader.GetString(1);
            }

            // 3. Detect which columns exist on `units` and `peripernalia`
            var distinctTypes = defects.Select(d => d.type).Distinct().ToList();

            var directTypeColumns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var periTypeColumns   = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var allCandidates = distinctTypes
                .SelectMany(t => FkCandidates(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (allCandidates.Any())
            {
                var inList = string.Join(",", allCandidates.Select(c => $"'{EscapeSqlString(c)}'"));

                using (var colCmd = new MySqlCommand($@"
                    SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'units'
                    AND COLUMN_NAME IN ({inList})", connection))
                using (var colReader = await colCmd.ExecuteReaderAsync())
                {
                    while (await colReader.ReadAsync())
                    {
                        var col = colReader.GetString(0);
                        var match = distinctTypes.FirstOrDefault(t =>
                            FkCandidates(t).Contains(col, StringComparer.OrdinalIgnoreCase));
                        if (match != null) directTypeColumns[match] = col;
                    }
                }

                var periTypes = distinctTypes.Where(t => !directTypeColumns.ContainsKey(t)).ToList();
                if (periTypes.Any())
                {
                    var periCandidates = periTypes
                        .SelectMany(t => FkCandidates(t))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    var periInList = string.Join(",", periCandidates.Select(c => $"'{EscapeSqlString(c)}'"));

                    using var periCmd = new MySqlCommand($@"
                        SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS
                        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'peripernalia'
                        AND COLUMN_NAME IN ({periInList})", connection);
                    using var periReader = await periCmd.ExecuteReaderAsync();
                    while (await periReader.ReadAsync())
                    {
                        var col = periReader.GetString(0);
                        var match = periTypes.FirstOrDefault(t =>
                            FkCandidates(t).Contains(col, StringComparer.OrdinalIgnoreCase));
                        if (match != null) periTypeColumns[match] = col;
                    }
                }
            }

            // 4. For each defect, resolve tag, unit_no, building, room
            var results = new List<object>();

            foreach (var defect in defects)
            {
                var t      = EscapeIdentifier(defect.type);
                var itemId = defect.itemId;
                string unitSubquery, buildingExpr, roomExpr;

                if (directTypeColumns.TryGetValue(defect.type, out var directCol))
                {
                    var fk = EscapeIdentifier(directCol);
                    unitSubquery = $"(SELECT u.id FROM units u WHERE u.`{fk}` = p.id LIMIT 1)";
                    buildingExpr = $@"COALESCE(
                        (SELECT b.name FROM units u JOIN loc l ON u.locid = l.id JOIN building b ON l.buildingid = b.id WHERE u.`{fk}` = p.id LIMIT 1),
                        (SELECT b.name FROM loc l JOIN building b ON l.buildingid = b.id WHERE l.id = p.locid))";
                    roomExpr = $@"COALESCE(
                        (SELECT r.name FROM units u JOIN loc l ON u.locid = l.id JOIN room r ON l.roomid = r.id WHERE u.`{fk}` = p.id LIMIT 1),
                        (SELECT r.name FROM loc l JOIN room r ON l.roomid = r.id WHERE l.id = p.locid))";
                }
                else if (periTypeColumns.TryGetValue(defect.type, out var periCol))
                {
                    var fk = EscapeIdentifier(periCol);
                    unitSubquery = $"(SELECT u.id FROM units u JOIN peripernalia pr ON u.peri_id = pr.id WHERE pr.`{fk}` = p.id LIMIT 1)";
                    buildingExpr = $@"COALESCE(
                        (SELECT b.name FROM units u JOIN peripernalia pr ON u.peri_id = pr.id JOIN loc l ON u.locid = l.id JOIN building b ON l.buildingid = b.id WHERE pr.`{fk}` = p.id LIMIT 1),
                        (SELECT b.name FROM loc l JOIN building b ON l.buildingid = b.id WHERE l.id = p.locid))";
                    roomExpr = $@"COALESCE(
                        (SELECT r.name FROM units u JOIN peripernalia pr ON u.peri_id = pr.id JOIN loc l ON u.locid = l.id JOIN room r ON l.roomid = r.id WHERE pr.`{fk}` = p.id LIMIT 1),
                        (SELECT r.name FROM loc l JOIN room r ON l.roomid = r.id WHERE l.id = p.locid))";
                }
                else
                {
                    unitSubquery = "NULL";
                    buildingExpr = "(SELECT b.name FROM loc l JOIN building b ON l.buildingid = b.id WHERE l.id = p.locid)";
                    roomExpr     = "(SELECT r.name FROM loc l JOIN room r ON l.roomid = r.id WHERE l.id = p.locid)";
                }

                var sql = $@"
                    SELECT
                        p.tag           AS tag,
                        {unitSubquery}  AS unit_no,
                        {buildingExpr}  AS building,
                        {roomExpr}      AS room
                    FROM `{t}` p
                    WHERE p.id = {itemId}
                    LIMIT 1";

                string? tag = null, building = null, room = null;
                int? unitNo = null;

                using (var itemCmd = new MySqlCommand(sql, connection))
                using (var itemReader = await itemCmd.ExecuteReaderAsync())
                {
                    if (await itemReader.ReadAsync())
                    {
                        tag      = itemReader.IsDBNull(0) ? null : itemReader.GetString(0);
                        unitNo   = itemReader.IsDBNull(1) ? null : Convert.ToInt32(itemReader[1]);
                        building = itemReader.IsDBNull(2) ? null : itemReader.GetString(2);
                        room     = itemReader.IsDBNull(3) ? null : itemReader.GetString(3);
                    }
                }

                results.Add(new
                {
                    id       = defect.id,
                    issue    = defect.text,
                    type     = displayNames.TryGetValue(defect.type, out var dn) ? dn : defect.type,
                    tag,
                    date     = defect.date.ToString("yyyy-MM-dd"),
                    time     = defect.date.ToString("hh:mm tt"),
                    unit_no  = unitNo,
                    building,
                    room,
                    status   = "Defective"
                });
            }

            return Ok(results);
        }
    }
}