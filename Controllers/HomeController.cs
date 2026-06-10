using inventoryweb.Filters;
using Microsoft.AspNetCore.Mvc;

namespace inventoryweb.Controllers
{
    [AuthGuard]
    public partial class HomeController : Controller
    {
        public IActionResult Dashboard()
        {
            return View("dashboard");
        }

        public IActionResult fullList()
        {
            return View("fulllist");
        }

        public IActionResult unit()
        {
            return View("unit");
        }

        public IActionResult borrow()
        {
            return View("borrow");
        }

        public IActionResult import()
        {
            return View("import");
        }

        public IActionResult statistics()
        {
            return View("statistics");
        }
    }
}