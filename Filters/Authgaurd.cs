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
            
            // Log to console what's happening
            Console.WriteLine($"[AuthGuard] SessionId: {session.Id}");
            Console.WriteLine($"[AuthGuard] Authenticated: {auth}");
            Console.WriteLine($"[AuthGuard] Cookie: {context.HttpContext.Request.Cookies[".Smart.Session"]}");

            if (auth != "true")
            {
                context.Result = new RedirectToActionResult("Index", "Login", null);
            }
        }
    }
}