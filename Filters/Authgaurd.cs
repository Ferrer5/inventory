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

            if (session.GetString("Authenticated") != "true")
            {
                context.Result = new RedirectToActionResult("Index", "Login", null);
                return;
            }

            // Invalidate session if password was changed since login
            var config = context.HttpContext.RequestServices.GetService<IConfiguration>();
            var currentVersion = config?["RuntimeAuth:PasswordVersion"]
                ?? config?["PASSWORD_VERSION"]
                ?? config?["Auth:PasswordVersion"]
                ?? "1";
            var sessionVersion = session.GetString("PasswordVersion") ?? "1";

            if (sessionVersion != currentVersion)
            {
                session.Clear();
                context.Result = new RedirectToActionResult("Index", "Login", null);
            }
        }
    }
}
