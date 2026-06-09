using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace inventoryweb.Filters
{
    public class AuthGuard : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var session = context.HttpContext.Session;

            // Force session to load
            _ = session.Id;

            var auth = session.GetString("Authenticated");

            if (auth != "true")
            {
                context.Result = new RedirectToActionResult("Index", "Login", null);
            }
        }
    }
}