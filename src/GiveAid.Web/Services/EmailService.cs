using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace GiveAid.Web.Services;

/// <summary>SMTP settings (appsettings.json -> "Smtp").</summary>
public class SmtpOptions
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public string FromAddress { get; set; } = "noreply@giveaid.org";
    public string FromName { get; set; } = "Give-AID";
}

public interface IEmailService
{
    /// <summary>Returns true when the message was sent (or written to the outbox folder).</summary>
    Task<bool> SendAsync(string to, string subject, string htmlBody);
}

/// <summary>
/// Sends mail through SMTP. When no SMTP host is configured (default for local development)
/// the message is saved as an .html file in App_Data/outbox so the workflow can still be demonstrated.
/// </summary>
public class EmailService : IEmailService
{
    private readonly SmtpOptions _opt;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<EmailService> _log;

    public EmailService(IOptions<SmtpOptions> opt, IWebHostEnvironment env, ILogger<EmailService> log)
    {
        _opt = opt.Value; _env = env; _log = log;
    }

    public async Task<bool> SendAsync(string to, string subject, string htmlBody)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_opt.Host))
            {
                var dir = Path.Combine(_env.ContentRootPath, "App_Data", "outbox");
                Directory.CreateDirectory(dir);
                var safeTo = new string(to.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
                var file = Path.Combine(dir, $"{DateTime.Now:yyyyMMdd_HHmmssfff}_{safeTo}.html");
                var content = $"<!-- To: {WebUtility.HtmlEncode(to)} | Subject: {WebUtility.HtmlEncode(subject)} -->\n{htmlBody}";
                await File.WriteAllTextAsync(file, content);
                return true;
            }

            using var client = new SmtpClient(_opt.Host, _opt.Port)
            {
                EnableSsl = _opt.EnableSsl,
                Credentials = string.IsNullOrWhiteSpace(_opt.UserName) ? null : new NetworkCredential(_opt.UserName, _opt.Password)
            };
            using var msg = new MailMessage
            {
                From = new MailAddress(_opt.FromAddress, _opt.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            msg.To.Add(to);
            await client.SendMailAsync(msg);
            return true;
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Failed to send e-mail to {To}", to);
            return false;
        }
    }
}
