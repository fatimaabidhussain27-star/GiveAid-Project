using GiveAid.Web.Data;
using GiveAid.Web.Models;

namespace GiveAid.Web.Services;

/// <summary>Writes security-relevant events (who, what, when, from which IP) to the AuditLogs table.</summary>
public interface IAuditService
{
    Task LogAsync(string action, string? userId, string? userName, string? details = null, bool success = true);
}

public class AuditService : IAuditService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<AuditService> _log;

    public AuditService(IServiceScopeFactory scopes, IHttpContextAccessor http, ILogger<AuditService> log)
    {
        _scopes = scopes; _http = http; _log = log;
    }

    /// <summary>Uses its own DbContext so a logging problem can never break (or be rolled back with) the real operation.</summary>
    public async Task LogAsync(string action, string? userId, string? userName, string? details = null, bool success = true)
    {
        try
        {
            var ctx = _http.HttpContext;
            var ua = ctx?.Request.Headers.UserAgent.ToString();
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.AuditLogs.Add(new AuditLog
            {
                OccurredOn = DateTime.Now,
                Action = Trim(action, 60)!,
                UserId = Trim(userId, 450),
                UserName = Trim(userName, 150),
                IpAddress = Trim(ctx?.Connection.RemoteIpAddress?.ToString(), 64),
                UserAgent = Trim(ua, 300),
                Details = Trim(details, 500),
                Success = success
            });
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Could not write audit log entry {Action}", action);
        }
    }

    private static string? Trim(string? value, int max)
        => string.IsNullOrEmpty(value) ? value : (value.Length <= max ? value : value.Substring(0, max));
}
