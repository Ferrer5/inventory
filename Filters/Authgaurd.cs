using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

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

            // Check if at least one tab is still alive (pinged within last 60s)
            var lastPingStr = session.GetString("LastPing");
            if (string.IsNullOrEmpty(lastPingStr) ||
                !DateTime.TryParse(lastPingStr, out var lastPing) ||
                DateTime.UtcNow - lastPing > TimeSpan.FromSeconds(60))
            {
                // All tabs have been closed — clear session and redirect to login
                session.Clear();
                context.Result = new RedirectToActionResult("Index", "Login", null);
            }
        }
    }
}