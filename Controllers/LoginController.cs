using inventoryweb.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace inventoryweb.Controllers
{
    public class LoginController : Controller
    {
        private readonly IConfiguration _config;
        private readonly IConfigurationRoot _configRoot;
        private readonly EmailService _emailService;
        private readonly IWebHostEnvironment _env;
        private const string AuthKey = "Authenticated";
        private const string TabsKey = "ActiveTabs";

        public LoginController(IConfiguration config, EmailService emailService, IWebHostEnvironment env)
        {
            _config = config;
            _configRoot = (IConfigurationRoot)config;
            _emailService = emailService;
            _env = env;
        }

        // GET /Login
        [HttpGet]
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString(AuthKey) == "true")
                return RedirectToAction("Dashboard", "Home");
            return View();
        }

        // POST /Login
        [HttpPost]
        public IActionResult Index(string password)
        {
            var systemPassword = _config["Auth:SystemPassword"];
            if (password == systemPassword)
            {
                HttpContext.Session.SetString(AuthKey, "true");
                HttpContext.Session.SetString(TabsKey, "[]");
                return RedirectToAction("Dashboard", "Home");
            }
            ViewBag.Error = "Incorrect password.";
            return View();
        }

        // POST /Login/Logout
        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }

        // POST /Login/RegisterTab — called when a new tab opens
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public IActionResult RegisterTab([FromBody] TabRequest req)
        {
            if (HttpContext.Session.GetString(AuthKey) != "true")
                return Unauthorized();

            var tabs = GetTabs();
            if (!tabs.Contains(req.TabId))
                tabs.Add(req.TabId);
            SaveTabs(tabs);
            return Ok();
        }

        // POST /Login/TabPing — heartbeat
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public IActionResult TabPing([FromBody] TabRequest req)
        {
            if (HttpContext.Session.GetString(AuthKey) != "true")
                return Unauthorized();

            // Re-register in case server restarted
            var tabs = GetTabs();
            if (!tabs.Contains(req.TabId))
                tabs.Add(req.TabId);
            SaveTabs(tabs);
            return Ok();
        }

        // POST /Login/TabClose — called when tab closes
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public IActionResult TabClose(string tabId)
        {
            var tabs = GetTabs();
            tabs.Remove(tabId);
            SaveTabs(tabs);

            if (tabs.Count == 0)
                HttpContext.Session.Clear();

            return Ok();
        }

        // GET /Login/ForgotPassword
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // POST /Login/ForgotPassword
        [HttpPost]
        [ActionName("ForgotPassword")]
        public async Task<IActionResult> ForgotPasswordPost()
        {
            var token = Guid.NewGuid().ToString("N");
            var expiry = DateTime.UtcNow.AddMinutes(30).ToString("o");

            await WriteAppSettingAsync("Auth:ResetToken", token);
            await WriteAppSettingAsync("Auth:ResetTokenExpiry", expiry);
            _configRoot.Reload();

            var recoveryEmail = _config["Auth:RecoveryEmail"]!;
            var host = $"{Request.Scheme}://{Request.Host}";
            var resetLink = $"{host}/Login/ResetPassword?token={token}";

            await _emailService.SendAsync(
                to: recoveryEmail,
                subject: "S.M.A.R.T. — Password Reset Request",
                body: $@"
                    <div style='font-family:Segoe UI,sans-serif;max-width:480px;margin:auto;'>
                        <div style='background:#1a1a2e;padding:18px 24px;border-radius:8px 8px 0 0;'>
                            <span style='color:#fff;font-size:16px;font-weight:600;'>S.M.A.R.T. System</span>
                        </div>
                        <div style='background:#fff;padding:28px 24px;border:1px solid #e5e7eb;border-radius:0 0 8px 8px;'>
                            <h2 style='color:#1a1a2e;font-size:20px;margin:0 0 12px;'>Password Reset</h2>
                            <p style='color:#6b7280;font-size:14px;margin:0 0 24px;'>Click the button below to set a new system password. This link expires in <strong>30 minutes</strong>.</p>
                            <a href='{resetLink}' style='display:inline-block;background:#1a1a2e;color:#fff;padding:12px 28px;border-radius:8px;text-decoration:none;font-size:15px;font-weight:600;'>Reset password</a>
                            <p style='color:#9ca3af;font-size:12px;margin:24px 0 0;'>If you didn't request this, ignore this email.</p>
                        </div>
                    </div>"
            );

            ViewBag.Success = "Reset link sent to the recovery email. It expires in 30 minutes.";
            return View();
        }

        // GET /Login/ResetPassword?token=...
        [HttpGet]
        public IActionResult ResetPassword(string token)
        {
            if (!IsValidToken(token))
            {
                ViewBag.InvalidToken = true;
                return View();
            }
            ViewBag.Token = token;
            return View();
        }

        // POST /Login/ResetPassword
        [HttpPost]
        public async Task<IActionResult> ResetPassword(string token, string newPassword, string confirmPassword)
        {
            if (!IsValidToken(token))
            {
                ViewBag.InvalidToken = true;
                return View();
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 4)
            {
                ViewBag.Token = token;
                ViewBag.Error = "Password must be at least 4 characters.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Token = token;
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            await WriteAppSettingAsync("Auth:SystemPassword", newPassword);
            await WriteAppSettingAsync("Auth:ResetToken", "");
            await WriteAppSettingAsync("Auth:ResetTokenExpiry", "");
            _configRoot.Reload();

            ViewBag.Success = "Password updated successfully. You can now log in.";
            return View();
        }

        // ── Helpers ──────────────────────────────────────────────────
        private bool IsValidToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            var stored = _config["Auth:ResetToken"];
            var expiryStr = _config["Auth:ResetTokenExpiry"];
            if (stored != token) return false;
            if (!DateTime.TryParse(expiryStr, out var expiry)) return false;
            return DateTime.UtcNow <= expiry;
        }

        private async Task WriteAppSettingAsync(string key, string value)
        {
            var filePath = Path.Combine(_env.ContentRootPath, "appsettings.json");
            var json = await System.IO.File.ReadAllTextAsync(filePath);
            var doc = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();

            var parts = key.Split(':');
            System.Text.Json.Nodes.JsonObject node = doc;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                if (node[parts[i]] is not System.Text.Json.Nodes.JsonObject child)
                {
                    child = new System.Text.Json.Nodes.JsonObject();
                    node[parts[i]] = child;
                }
                node = child;
            }
            node[parts[^1]] = value;

            var options = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
            await System.IO.File.WriteAllTextAsync(filePath, doc.ToJsonString(options));
        }

        private List<string> GetTabs()
        {
            var json = HttpContext.Session.GetString(TabsKey);
            if (string.IsNullOrEmpty(json)) return new List<string>();
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }

        private void SaveTabs(List<string> tabs)
        {
            HttpContext.Session.SetString(TabsKey, JsonSerializer.Serialize(tabs));
        }
    }

    public class TabRequest
    {
        public string TabId { get; set; } = "";
    }
}