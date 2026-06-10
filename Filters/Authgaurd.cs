using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text.Json;

namespace inventoryweb.Filters
{
    public class AuthGuard : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var session = context.HttpContext.Session;
            _ = session.Id;

            var auth = session.GetString("Authenticated");
            if (auth != "true")
            {
                context.Result = new RedirectToActionResult("Index", "Login", null);
                return;
            }

            // Check at least one active tab exists
            var tabsJson = session.GetString("ActiveTabs");
            if (string.IsNullOrEmpty(tabsJson))
            {
                session.Clear();
                context.Result = new RedirectToActionResult("Index", "Login", null);
                return;
            }

            var tabs = JsonSerializer.Deserialize<List<string>>(tabsJson) ?? new List<string>();
            if (tabs.Count == 0)
            {
                session.Clear();
                context.Result = new RedirectToActionResult("Index", "Login", null);
            }
        }
    }
}