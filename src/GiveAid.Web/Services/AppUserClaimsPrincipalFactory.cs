using System.Security.Claims;
using GiveAid.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GiveAid.Web.Services;

/// <summary>
/// Adds the member's full name and two-factor flag to the login cookie so pages (navbar, admin gate)
/// do not have to query the database on every request.
/// </summary>
public class AppUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public AppUserClaimsPrincipalFactory(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager,
        IOptions<IdentityOptions> options) : base(userManager, roleManager, options) { }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim("FullName", string.IsNullOrWhiteSpace(user.FullName) ? (user.UserName ?? "") : user.FullName));
        identity.AddClaim(new Claim("tfa", user.TwoFactorEnabled ? "1" : "0"));
        return identity;
    }
}
