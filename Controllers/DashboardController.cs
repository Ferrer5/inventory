using Microsoft.AspNetCore.Mvc;

namespace inventoryweb.Controllers;

public class DashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}