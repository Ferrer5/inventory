using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Microsoft.Extensions.Configuration;
using inventoryweb.Controllers;
using MailKit.Net.Smtp;
using MimeKit;

namespace inventoryweb.Controllers
{
    [ApiController]
    [Route("api/password")]
    public class PasswordController : ControllerBase
    {
        private readonly string? _connStr;
        private readonly IConfiguration _config;
        private static Dictionary<string, (string otp, DateTime expiry)> _otpStore = new();

        public PasswordController(IConfiguration config)
        {
            _config = config;
            _connStr = config.GetConnectionString("DefaultConnection");
        }

        [HttpPost("send-otp")]
        public async Task<IActionResult> SendOtp([FromBody] OtpRequest request)
        {
            if (string.IsNullOrEmpty(request.Email))
                return BadRequest(new { 
                    message = "Please enter your email" 
                });

            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var query = new MySqlCommand(
                    "SELECT studentid FROM studentinfo WHERE email = @email", connection);
                query.Parameters.AddWithValue("@email", request.Email);
                var result = await query.ExecuteScalarAsync();

                if (result == null)
                    return NotFound(new { 
                        message = "Email not yet registered" 
                    });

                string otp = new Random().Next(100000, 999999).ToString();
                _otpStore[request.Email] = (otp, DateTime.UtcNow.AddMinutes(5));

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(
                    _config["Email:DisplayName"],
                    _config["Email:From"] ?? ""));
                message.To.Add(MailboxAddress.Parse(request.Email));
                message.Subject = "Your OTP Code - Resource Management System";
                message.Body = new TextPart("html")
                {
                    Text = $@"
                        <div style='font-family:Roboto,sans-serif;padding:30px;max-width:400px;'>
                            <h2 style='color:#313232;'>One Time Password</h2>
                            <p>Your OTP code is:</p>
                            <h1 style='letter-spacing:12px;color:#313232;font-size:40px;'>{otp}</h1>
                            <p>This code expires in <b>5 minutes</b>.</p>
                            <p style='color:#888;font-size:12px;'>If you did not request this, ignore this email.</p>
                        </div>"
                };

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(_config["Email:From"] ?? "", _config["Email:Password"] ?? "");
                await smtp.SendAsync(message);
                await smtp.DisconnectAsync(true);

                return Ok(new { message = "OTP sent successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Server error: " + ex.Message });
            }
        }

        [HttpPost("verify-otp")]
        public IActionResult VerifyOtp([FromBody] VerifyOtpRequest request)
        {
            if (!_otpStore.ContainsKey(request.Email))
                return BadRequest(new { message = "No OTP found. Please request a new one." });

            var (otp, expiry) = _otpStore[request.Email];

            if (DateTime.UtcNow > expiry)
            {
                _otpStore.Remove(request.Email);
                return BadRequest(new { message = "OTP has expired. Please request a new one." });
            }

            if (otp != request.Otp)
                return BadRequest(new { message = "Incorrect OTP." });

            return Ok(new { message = "OTP verified." });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            if (!_otpStore.ContainsKey(request.Email))
                return BadRequest(new {
                     message = "Invalid OTP. Please request a new one." 
                });

            var (otp, expiry) = _otpStore[request.Email];

            if (DateTime.UtcNow > expiry || otp != request.Otp)
                return BadRequest(new { 
                    message = "Invalid or expired OTP." 
                });

            try
            {
                using var connection = new MySqlConnection(_connStr);
                await connection.OpenAsync();

                var getIdCmd = new MySqlCommand(
                    "SELECT studentid FROM studentinfo WHERE email = @email", connection);
                getIdCmd.Parameters.AddWithValue("@email", request.Email);
                var studentId = await getIdCmd.ExecuteScalarAsync();

                if (studentId == null)
                    return NotFound(new { 
                        message = "User not found." 
                    });

                string hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
                var change = new MySqlCommand(
                    "UPDATE accounts SET password = @pwd WHERE userid = @uid", connection);
                change.Parameters.AddWithValue("@pwd", hashedPassword);
                change.Parameters.AddWithValue("@uid", studentId);
                await change.ExecuteNonQueryAsync();

                _otpStore.Remove(request.Email);

                return Ok(new { message = "Password reset successful!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Server error: " + ex.Message });
            }
        }
    }

    public class OtpRequest { public string Email { get; set; } = ""; }
    public class VerifyOtpRequest { public string Email { get; set; } = ""; public string Otp { get; set; } = ""; }
    public class ResetPasswordRequest { public string Email { get; set; } = ""; public string Otp { get; set; } = ""; public string NewPassword { get; set; } = ""; }
}