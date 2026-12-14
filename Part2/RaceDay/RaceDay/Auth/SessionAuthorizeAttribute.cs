using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace RaceDay.Auth
{
    /* Guards an endpoint using the server-side session.
       [SessionAuthorize]                      any logged-in user
       [SessionAuthorize(Roles.Organiser)]     Organisers only
       Not logged in -> 401 Unauthorized.  Logged in as the wrong role -> 403 Forbidden. */
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class SessionAuthorizeAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string[] _allowedRoles;

        public SessionAuthorizeAttribute(params string[] allowedRoles)
        {
            _allowedRoles = allowedRoles;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var session = context.HttpContext.Session;

            /* Read what login stored (null if nobody is logged in) */
            int? userId = session.GetInt32(SessionKeys.UserId);
            string? role = session.GetString(SessionKeys.Role);

            if (userId == null)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            /* A role is required and this user does not have it */
            if (_allowedRoles.Length > 0 && !_allowedRoles.Contains(role))
            {
                context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
                return;
            }

        }
    }
}
