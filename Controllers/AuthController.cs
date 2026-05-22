using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using inventoryweb.Models;
using Microsoft.Extensions.Configuration;

namespace inventoryweb.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly string?  _connStr;

        public AuthController(IConfiguration config)

        {
            _connStr = config.GetConnectionString("DefaultConnection");
        }

        [HttpPost("signup")]
        public async Task<IActionResult> Signup([FromBody] SignupRequest req)
        {
            if (req == null)
                return BadRequest(new { 
                    message = "Invalid request." 
                });

            try
            {
                using var conn = new MySqlConnection(_connStr);
                await conn.OpenAsync();

                var check = new MySqlCommand("SELECT COUNT(*) FROM accounts WHERE userid = @userid", conn);
                check.Parameters.AddWithValue("@userid", req.Id_Number);
                var exists = Convert.ToInt32(await check.ExecuteScalarAsync());
                if (exists > 0)
                    return Conflict(new { message = "ID Number Already Registered." });

                object? sectionId;

                var section = new MySqlCommand("SELECT id FROM yands WHERE yearandsection = @ys", conn);
                section.Parameters.AddWithValue("@ys", req.Section);
                sectionId = await section.ExecuteScalarAsync();

                if (sectionId == null || sectionId == DBNull.Value)
                {
                    var insertSection = new MySqlCommand("INSERT INTO yands (yearandsection) VALUES (@ys); SELECT LAST_INSERT_ID();", conn);
                    insertSection.Parameters.AddWithValue("@ys", req.Section);
                    sectionId = await insertSection.ExecuteScalarAsync();
                }

                var studentCmd = new MySqlCommand(@"INSERT INTO studentinfo (studentid, studentfname, studentlname, studentmname, mobilenum, email, yearandsection)VALUES (@sid, @fname, @lname, @mname, @phone, @email, @ys)", conn);

                studentCmd.Parameters.AddWithValue("@sid", req.Id_Number);
                studentCmd.Parameters.AddWithValue("@fname", req.First_Name);
                studentCmd.Parameters.AddWithValue("@lname", req.Last_Name);
                studentCmd.Parameters.AddWithValue("@mname", req.Middle_Name ?? ""); // ok ra wala value
                studentCmd.Parameters.AddWithValue("@phone", req.Phone ?? "");
                studentCmd.Parameters.AddWithValue("@email", req.Email);
                studentCmd.Parameters.AddWithValue("@ys", sectionId);
                await studentCmd.ExecuteNonQueryAsync();

                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(req.Password);
                var accountCmd = new MySqlCommand("INSERT INTO accounts (userid, password) VALUES (@uid, @pwd)", conn);
                accountCmd.Parameters.AddWithValue("@uid", req.Id_Number);
                accountCmd.Parameters.AddWithValue("@pwd", hashedPassword);
                await accountCmd.ExecuteNonQueryAsync();

                var notifMsg = $"{req.First_Name} {req.Last_Name} ({req.Id_Number}) has created an account.";
                var notifCmd = new MySqlCommand(
                    "INSERT INTO notifications (notif, `read`, studentid) VALUES (@msg, 0, @uid)", conn);
                notifCmd.Parameters.AddWithValue("@msg", notifMsg);
                notifCmd.Parameters.AddWithValue("@uid", req.Id_Number);
                await notifCmd.ExecuteNonQueryAsync();

                return Ok(new { message = "Signup successful!" });

                
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Server error: " + ex.Message });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest req)
        {
            if (req == null)
                return BadRequest(new
                {
                    message = "Invalid request"
                });

                try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var accountCmd = new MySqlCommand("SELECT password FROM accounts WHERE userid = @uid", connection);
                accountCmd.Parameters.AddWithValue("@uid", req.Id_Number);
                var hashed = await accountCmd.ExecuteScalarAsync() as string;

                if (hashed == null)
                    return Unauthorized(new
                    {
                        message = "Invalid ID Number or Password."
                    });

                if (!BCrypt.Net.BCrypt.Verify(req.Password, hashed))
                    return Unauthorized(new
                    {
                        message = "Invalid ID Number or Password."
                    });

                var studentCmd = new MySqlCommand(@"SELECT s.studentid, s.studentfname, s.studentlname, s.studentmname, s.email, s.mobilenum, y.yearandsection FROM studentinfo s LEFT JOIN yands y ON s.yearandsection = y.id WHERE s.studentid = @sid", connection);
                studentCmd.Parameters.AddWithValue("@sid", req.Id_Number);

                using var read = await studentCmd.ExecuteReaderAsync();

                if (await read.ReadAsync())
                {
                    return Ok(new
                    {
                        message = "Login Successful!",
                        student = new
                        {
                            id = read["studentid"],
                            firstName = read["studentfname"],
                            lastName = read["studentlname"],
                            middleName = read["studentmname"],
                            email = read["email"],
                            phone = read["mobilenum"],
                            section = read["yearandsection"]
                        }
                    });
                }

                return NotFound(new
                {
                    message = "Student not registered."
                });

            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Server error: " + ex.Message 
                });
            }
        }

        [HttpPost("update")]
public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
{
    if (request == null)
        return BadRequest(new { message = "Invalid request" });

    try
    {
        using var conn = new MySqlConnection(_connStr);
        await conn.OpenAsync();

        // Get section id from yands
        var secCmd = new MySqlCommand(
            "SELECT id FROM yands WHERE yearandsection = @sec", conn);
        secCmd.Parameters.AddWithValue("@sec", request.Section);
        var secId = await secCmd.ExecuteScalarAsync();

        if (secId == null || secId == DBNull.Value)
            return BadRequest(new { message = "Invalid section selected" });

        // Update studentinfo
        var updateCmd = new MySqlCommand(@"
            UPDATE studentinfo SET
                email = @email,
                mobilenum = @phone,
                yearandsection = @sec
            WHERE studentid = @id", conn);
        updateCmd.Parameters.AddWithValue("@email", request.Email);
        updateCmd.Parameters.AddWithValue("@phone", request.Phone ?? "");
        updateCmd.Parameters.AddWithValue("@sec", secId);
        updateCmd.Parameters.AddWithValue("@id", request.StudentId);
        await updateCmd.ExecuteNonQueryAsync();

        // Update password only if provided
        if (!string.IsNullOrEmpty(request.Password))
        {
            var hash = BCrypt.Net.BCrypt.HashPassword(request.Password);
            var passCmd = new MySqlCommand(
                "UPDATE accounts SET password = @pass WHERE userid = @id", conn);
            passCmd.Parameters.AddWithValue("@pass", hash);
            passCmd.Parameters.AddWithValue("@id", request.StudentId);
            await passCmd.ExecuteNonQueryAsync();
        }

        return Ok(new { message = "Profile updated successfully." });
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { message = "Error: " + ex.Message });
    }
}


        [HttpGet("sections")]
        public async Task<IActionResult> GetSections()
        {
            try {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var query = new MySqlCommand("SELECT id, yearandsection FROM yands ORDER BY yearandsection", connection);
                var sections = new List<object>();
                using var reader = await query.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    sections.Add(new
                    {
                        id = reader["id"],
                        yearAndSection = reader["yearandsection"]
                    });
                }

                return Ok(sections);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Error: " + ex.Message
                });
            }
        }

        
    }
}
