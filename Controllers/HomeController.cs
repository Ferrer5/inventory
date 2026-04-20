using AspNetCoreGeneratedDocument;
using Microsoft.AspNetCore.Mvc;

namespace inventoryweb.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View("dashboard");
        }
    }
}