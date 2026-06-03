using inventoryweb.Services;
using Microsoft.AspNetCore.Mvc;

namespace inventoryweb.Controllers
{
    public class LoginController : Controller
    {
        private readonly IConfiguration _config;
        private readonly EmailService _emailService;

        public LoginController(IConfiguration config, EmailService emailService)
        {
            _config = config;
            _emailService = emailService;
        }

        // GET /Login
        [HttpGet]
        public IActionResult Index()
        {
            if (HttpContext.Session.GetString("Authenticated") == "true")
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
                HttpContext.Session.SetString("Authenticated", "true");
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
    }
}