using GiveAid.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GiveAid.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin Panel gate. Anyone who is not a signed-in administrator simply gets a 404 page - typing /Admin in the
/// address bar shows no login form and does not reveal that an admin area exists. Administrators sign in from the
/// normal Login page and are sent to the dashboard automatically.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AdminOnlyAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated != true || !user.IsInRole(DbSeeder.AdminRole))
            context.Result = new NotFoundResult();
    }
}
