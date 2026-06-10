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

            if (session.GetString("Authenticated") != "true")
            {
                context.Result = new RedirectToActionResult("Index", "Login", null);
                return;
            }

            // If tabs list is empty, the user closed all tabs and hasn't re-registered yet.
            // Allow through — RegisterTab in _TabSession.cshtml will re-add the tab.
            // This prevents logout on navigation since visibilitychange + RegisterTab
            // fire in quick succession.
        }
    }
}