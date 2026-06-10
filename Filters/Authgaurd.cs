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
            }
        }
    }
}