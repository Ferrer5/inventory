using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Microsoft.Extensions.Configuration;
using inventoryweb.Models;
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
                var fromEmail = _config["Email:From"] ?? throw new InvalidOperationException("Email:From not configured");
                var displayName = _config["Email:DisplayName"] ?? "Simplified Monitoring And Resource Tracking";
                message.From.Add(new MailboxAddress(displayName, fromEmail));
                message.To.Add(MailboxAddress.Parse(request.Email));
                message.Subject = "Your OTP Code - Simplified Monitoring And Resource Tracking";
                message.Body = new TextPart("html")
{
    Text = $@"
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='UTF-8'>
        <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    </head>
    <body style='margin:0; padding:0; background-color:#f0f0f0; font-family:Poppins, Roboto, sans-serif;'>
        <table width='100%' cellpadding='0' cellspacing='0' style='background:#f0f0f0; padding: 40px 0;'>
            <tr>
                <td align='center'>
                    <table width='400' cellpadding='0' cellspacing='0' style='background:#ffffff; border-radius:24px; overflow:hidden; box-shadow: 0 10px 30px rgba(0,0,0,0.1);'>
                        
                        <!-- Header -->
                        <tr>
                            <td style='background:#313232; padding: 32px 32px 24px; text-align:center;'>
                                <div style='font-size:13px; color:#aaaaaa; letter-spacing:2px; text-transform:uppercase; margin-bottom:8px;'>Simplified Monitoring And Resource Tracking</div>
                                <div style='font-size:26px; font-weight:700; color:#ffffff;'>Verification Code</div>
                            </td>
                        </tr>

                        <!-- Body -->
                        <tr>
                            <td style='padding: 36px 32px 28px;'>
                                <p style='margin:0 0 8px; font-size:14px; color:#555555;'>Hello,</p>
                                <p style='margin:0 0 28px; font-size:14px; color:#555555; line-height:1.6;'>
                                    Use the code below to verify your identity. This code is valid for <b style='color:#313232;'>5 minutes</b>.
                                </p>

                                <!-- OTP Box -->
                                <div style='background:#f4f8ff; border:1px solid #e8edf5; border-radius:16px; padding: 28px 16px; text-align:center; margin-bottom:28px;'>
                                    <div style='font-size:11px; color:#999; letter-spacing:1.5px; text-transform:uppercase; margin-bottom:12px;'>Your OTP Code</div>
                                    <div style='letter-spacing:16px; color:#313232; font-size:42px; font-weight:700; padding-left:16px;'>{otp}</div>
                                </div>

                                <!-- Timer badge -->
                                <div style='text-align:center; margin-bottom:28px;'>
                                    <span style='display:inline-block; background:#000000; color:#FFFFFF; font-size:12px; font-weight:600; padding:6px 16px; border-radius:20px; border:1px solid #ffc107;'>
                                        Expires in 5 minutes
                                    </span>
                                </div>

                                <p style='margin:0; font-size:12px; color:#aaaaaa; text-align:center; line-height:1.6;'>
                                    If you did not request this code, you can safely ignore this email.<br>
                                    Do not share this code with anyone.
                                </p>
                            </td>
                        </tr>

                        <!-- Footer -->
                        <tr>
                            <td style='background:#f8f9fa; border-top:1px solid #f0f0f0; padding:20px 32px; text-align:center;'>
                                <p style='margin:0; font-size:11px; color:#bbbbbb; letter-spacing:0.5px;'>
                                    © {DateTime.Now.Year} S.M.A.R.T.
                                </p>
                            </td>
                        </tr>

                    </table>
                </td>
            </tr>
        </table>
    </body>
    </html>"
};

                using var smtp = new SmtpClient();
                var smtpHost = _config["Smtp:Host"] ?? "smtp.gmail.com";
                var smtpPort = int.TryParse(_config["Smtp:Port"], out var configuredPort)
                    ? configuredPort
                    : 587;
                var enableSsl = !bool.TryParse(_config["Smtp:EnableSsl"], out var configuredSsl)
                    || configuredSsl;
                var socketOptions = enableSsl
                    ? MailKit.Security.SecureSocketOptions.StartTls
                    : MailKit.Security.SecureSocketOptions.None;
                await smtp.ConnectAsync(smtpHost, smtpPort, socketOptions);
                await smtp.AuthenticateAsync(_config["Smtp:Username"], _config["Smtp:Password"]);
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
}
