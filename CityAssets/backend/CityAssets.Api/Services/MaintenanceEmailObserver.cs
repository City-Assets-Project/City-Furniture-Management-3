using System.Net;
using System.Net.Mail;
using CityAssets.Core.Entities;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CityAssets.Api.Services;

public sealed class SmtpOptions
{
    public string? Host { get; init; }
    public int Port { get; init; } = 1025;
    public string From { get; init; } = "no-reply@cityassets.local";
    public string? Username { get; init; }
    public string? Password { get; init; }
    public bool EnableSsl { get; init; }
}

public sealed class MaintenanceEmailObserver(AppDbContext db, IOptions<SmtpOptions> options,
    IConfiguration configuration, ILogger<MaintenanceEmailObserver> logger) : IMaintenanceNotificationObserver
{
    public async Task OnCommittedAsync(IReadOnlyList<Notification> notifications, CancellationToken ct)
    {
        var smtp = options.Value;
        if (string.IsNullOrWhiteSpace(smtp.Host)) return;
        var userIds = notifications.Select(n => n.UserId).Distinct().ToArray();
        var recipients = await db.Users.AsNoTracking().Where(u => u.IsActive && userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Email, ct);
        var baseUrl = (configuration["App:FrontendUrl"] ?? "http://localhost:4200").TrimEnd('/');
        using var client = new SmtpClient(smtp.Host, smtp.Port) { EnableSsl = smtp.EnableSsl };
        if (!string.IsNullOrWhiteSpace(smtp.Username))
            client.Credentials = new NetworkCredential(smtp.Username, smtp.Password);

        foreach (var item in notifications)
        {
            if (!recipients.TryGetValue(item.UserId, out var email) || !MailAddress.TryCreate(email, out var recipient))
                continue;
            using var message = new MailMessage { From = new MailAddress(smtp.From), Subject = item.Title,
                Body = $"{item.Message}\n\n{baseUrl}{item.Link}" };
            message.To.Add(recipient);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(8));
            try { await client.SendMailAsync(message, timeout.Token); }
            catch (Exception ex) when (ex is SmtpException or OperationCanceledException)
            {
                logger.LogWarning(ex, "Email delivery failed for notification {NotificationId}.", item.Id);
            }
        }
    }
}
