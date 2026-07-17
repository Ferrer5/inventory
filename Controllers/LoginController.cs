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
        private readonly string _runtimeAuthPath;
        private const string AuthKey = "Authenticated";
        private const string TabsKey = "ActiveTabs";

        public LoginController(IConfiguration config, EmailService emailService, IWebHostEnvironment env)
        {
            _config = config;
            _configRoot = (IConfigurationRoot)config;
            _emailService = emailService;
            var runtimeConfigDir = config["RUNTIME_CONFIG_DIR"];
            if (string.IsNullOrWhiteSpace(runtimeConfigDir))
                runtimeConfigDir = Path.Combine(env.ContentRootPath, "runtime");
            _runtimeAuthPath = Path.Combine(runtimeConfigDir, "authsettings.json");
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
            var systemPassword = GetAuthValue("SystemPassword", "SYSTEM_PASSWORD");
            if (!string.IsNullOrEmpty(systemPassword) && password == systemPassword)
            {
                HttpContext.Session.SetString(AuthKey, "true");
                HttpContext.Session.SetString(TabsKey, "[]");
                HttpContext.Session.SetString(
                    "PasswordVersion",
                    GetAuthValue("PasswordVersion", "PASSWORD_VERSION") ?? "1");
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

        // POST /Login/RegisterTab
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

        // POST /Login/TabClose
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public IActionResult TabClose(string tabId)
        {
            // Just remove the tab — don't clear session immediately.
            // visibilitychange fires on navigation too, so clearing here logs out on nav.
            // AuthGuard handles session expiry via empty tabs list check.
            var tabs = GetTabs();
            tabs.Remove(tabId);
            SaveTabs(tabs);
            return Ok();
        }

        // GET /Login/ForgotPassword
        [HttpGet]
        public IActionResult ForgotPassword() => View();

        // POST /Login/ForgotPassword
        [HttpPost]
        [ActionName("ForgotPassword")]
        public async Task<IActionResult> ForgotPasswordPost()
        {
            var token = Guid.NewGuid().ToString("N");
            var expiry = DateTime.UtcNow.AddMinutes(30).ToString("o");

            await WriteRuntimeAuthSettingAsync("ResetToken", token);
            await WriteRuntimeAuthSettingAsync("ResetTokenExpiry", expiry);
            _configRoot.Reload();

            var recoveryEmail = GetAuthValue("RecoveryEmail", "RECOVERY_EMAIL")
                ?? throw new InvalidOperationException("Recovery email is not configured.");
            var host = $"{Request.Scheme}://{Request.Host}";
            var resetLink = $"{host}/Login/ResetPassword?token={token}";

            await _emailService.SendAsync(
                to: recoveryEmail,
                subject: "S.M.A.R.T. — Password Reset Request",
                body: $@"<div style='font-family:Segoe UI,sans-serif;max-width:480px;margin:auto;'>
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

        // GET /Login/ResetPassword
        [HttpGet]
        public IActionResult ResetPassword(string token)
        {
            if (!IsValidToken(token)) { ViewBag.InvalidToken = true; return View(); }
            ViewBag.Token = token;
            return View();
        }

        // POST /Login/ResetPassword
        [HttpPost]
        public async Task<IActionResult> ResetPassword(string token, string newPassword, string confirmPassword)
        {
            if (!IsValidToken(token)) { ViewBag.InvalidToken = true; return View(); }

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

            await WriteRuntimeAuthSettingAsync("SystemPassword", newPassword);
            await WriteRuntimeAuthSettingAsync("ResetToken", "");
            await WriteRuntimeAuthSettingAsync("ResetTokenExpiry", "");
            // Bump password version to invalidate all active sessions
            var currentVersion = int.TryParse(
                GetAuthValue("PasswordVersion", "PASSWORD_VERSION"), out var v) ? v : 1;
            await WriteRuntimeAuthSettingAsync("PasswordVersion", (currentVersion + 1).ToString());
            _configRoot.Reload();

            ViewBag.Success = "Password updated successfully. All active sessions have been logged out.";
            return View();
        }

        // ── Helpers ──────────────────────────────────────────────────
        private bool IsValidToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return false;
            var stored = GetAuthValue("ResetToken");
            var expiryStr = GetAuthValue("ResetTokenExpiry");
            if (stored != token) return false;
            if (!DateTime.TryParse(expiryStr, out var expiry)) return false;
            return DateTime.UtcNow <= expiry;
        }

        private string? GetAuthValue(string key, string? environmentKey = null)
        {
            var runtimeValue = _config[$"RuntimeAuth:{key}"];
            if (runtimeValue is not null) return runtimeValue;

            if (environmentKey is not null)
            {
                var environmentValue = _config[environmentKey];
                if (environmentValue is not null) return environmentValue;
            }

            return _config[$"Auth:{key}"];
        }

        private async Task WriteRuntimeAuthSettingAsync(string key, string value)
        {
            var directory = Path.GetDirectoryName(_runtimeAuthPath)!;
            Directory.CreateDirectory(directory);

            System.Text.Json.Nodes.JsonObject doc;
            if (System.IO.File.Exists(_runtimeAuthPath))
            {
                var json = await System.IO.File.ReadAllTextAsync(_runtimeAuthPath);
                doc = System.Text.Json.Nodes.JsonNode.Parse(json)?.AsObject()
                    ?? new System.Text.Json.Nodes.JsonObject();
            }
            else
            {
                doc = new System.Text.Json.Nodes.JsonObject();
            }

            if (doc["RuntimeAuth"] is not System.Text.Json.Nodes.JsonObject auth)
            {
                auth = new System.Text.Json.Nodes.JsonObject();
                doc["RuntimeAuth"] = auth;
            }
            auth[key] = value;

            var options = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
            await System.IO.File.WriteAllTextAsync(_runtimeAuthPath, doc.ToJsonString(options));
        }

        private List<string> GetTabs()
        {
            var json = HttpContext.Session.GetString(TabsKey);
            if (string.IsNullOrEmpty(json)) return new List<string>();
            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }

        private void SaveTabs(List<string> tabs) =>
            HttpContext.Session.SetString(TabsKey, JsonSerializer.Serialize(tabs));
    }

    public class TabRequest
    {
        public string TabId { get; set; } = "";
    }
}
