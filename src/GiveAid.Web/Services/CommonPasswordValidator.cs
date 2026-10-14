using GiveAid.Web.Models;
using Microsoft.AspNetCore.Identity;

namespace GiveAid.Web.Services;

/// <summary>
/// Extra password rules on top of Identity's length/character rules: rejects very common passwords,
/// obvious keyboard/number sequences, and passwords that contain the member's e-mail name or own name.
/// </summary>
public class CommonPasswordValidator : IPasswordValidator<ApplicationUser>
{
    private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "password1", "password123", "passw0rd", "p@ssw0rd", "p@ssword1", "12345678", "123456789", "1234567890",
        "qwerty123", "qwertyuiop", "iloveyou", "admin123", "welcome1", "welcome123", "letmein123", "abc12345", "abcd1234",
        "pakistan123", "karachi123", "lahore123", "giveaid123", "donate123", "charity123", "changeme", "changeme123"
    };

    private static readonly string[] BannedParts = { "password", "qwerty", "letmein", "iloveyou", "123456", "abcdef", "admin123" };

    public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        var errors = new List<IdentityError>();
        var pwd = password ?? string.Empty;
        var lower = pwd.ToLowerInvariant();

        if (Common.Contains(pwd) || BannedParts.Any(part => lower.Contains(part)))
            errors.Add(new IdentityError { Code = "CommonPassword", Description = "This password is too common or easy to guess. Choose something more unique." });

        var local = ((user.Email ?? user.UserName ?? string.Empty).Split('@')[0]).ToLowerInvariant();
        if (local.Length >= 4 && lower.Contains(local))
            errors.Add(new IdentityError { Code = "PasswordContainsEmail", Description = "The password must not contain your e-mail name." });

        foreach (var part in (user.FullName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.Length >= 4 && lower.Contains(part.ToLowerInvariant()))
            {
                errors.Add(new IdentityError { Code = "PasswordContainsName", Description = "The password must not contain your name." });
                break;
            }
        }

        return Task.FromResult(errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed(errors.ToArray()));
    }
}
