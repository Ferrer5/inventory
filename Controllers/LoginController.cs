using inventoryweb.Services;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace inventoryweb.Controllers
{
    public class LoginController : Controller
    {
        private readonly IConfiguration _config;
        private readonly EmailService _emailService;
        private const string AuthKey = "Authenticated";
        private const string TabsKey = "ActiveTabs";

        public LoginController(IConfiguration config, EmailService emailService)
        {
            _config = config;
            _emailService = emailService;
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

        // POST /Login/RegisterTab  — called when a new tab loads a protected page
        [HttpPost]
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

        // POST /Login/UnregisterTab  — called via sendBeacon when a tab closes
        [HttpPost]
        public IActionResult UnregisterTab(string tabId)
        {
            var tabs = GetTabs();
            tabs.Remove(tabId);
            SaveTabs(tabs);

            // If no tabs remain, clear the session
            if (tabs.Count == 0)
                HttpContext.Session.Clear();

            return Ok();
        }

        // POST /Login/Logout  — manual logout button
        [HttpPost]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }

        // GET /Login/ForgotPassword
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // POST /Login/ForgotPassword
        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            var recoveryEmail = _config["Auth:RecoveryEmail"];
            if (email?.Trim().ToLower() != recoveryEmail?.Trim().ToLower())
            {
                ViewBag.Error = "That email is not authorized for recovery.";
                return View();
            }

            var systemPassword = _config["Auth:SystemPassword"];
            await _emailService.SendAsync(
                to: recoveryEmail!,
                subject: "Inventory System — Password Recovery",
                body: $"Your current system password is: <strong>{systemPassword}</strong>"
            );

            ViewBag.Success = "Password sent to your recovery email.";
            return View();
        }

        // ── Helpers ──────────────────────────────────────────────────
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