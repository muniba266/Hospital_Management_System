using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using HMS.Helpers;

namespace HMS.Helpers
{
    /// <summary>
    /// [AuthRequired] — ensures user is logged in.
    /// [AuthRequired(Roles = "Admin,Doctor")] — restricts to roles.
    /// </summary>
    public class AuthRequiredAttribute : ActionFilterAttribute
    {
        public string Roles { get; set; } = "";

        public override void OnActionExecuting(ActionExecutingContext ctx)
        {
            var session = ctx.HttpContext.Session;
            var userId = session.GetUserId();
            if (userId == null)
            {
                ctx.Result = new RedirectToActionResult("Login", "Account", null);
                return;
            }

            if (!string.IsNullOrEmpty(Roles))
            {
                var role = session.GetRole();
                var allowed = Roles.Split(',', System.StringSplitOptions.RemoveEmptyEntries);
                bool ok = false;
                foreach (var r in allowed)
                    if (string.Equals(r.Trim(), role, System.StringComparison.OrdinalIgnoreCase)) { ok = true; break; }
                if (!ok)
                {
                    ctx.Result = new RedirectToActionResult("AccessDenied", "Account", null);
                }
            }

            base.OnActionExecuting(ctx);
        }
    }
}
