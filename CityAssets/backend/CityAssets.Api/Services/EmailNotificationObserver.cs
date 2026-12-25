using CityAssets.Core.Entities;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public class EmailNotificationObserver : IMaintenanceNotificationObserver
{
    private readonly AppDbContext _db;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<EmailNotificationObserver> _logger;

    public EmailNotificationObserver(
        AppDbContext db,
        IEmailSender emailSender,
        ILogger<EmailNotificationObserver> logger)
    {
        _db = db;
        _emailSender = emailSender;
        _logger = logger;
    }

    public async Task OnCommittedAsync(
        IReadOnlyList<Notification> notifications,
        CancellationToken ct)
    {
        var userIds = notifications
            .Select(n => n.UserId)
            .Distinct()
            .ToList();

        var users = await _db.Users
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id) && u.IsActive)
            .ToDictionaryAsync(u => u.Id, ct);

        foreach (var notification in notifications)
        {
            if (!users.TryGetValue(notification.UserId, out var user))
                continue;

            if (string.IsNullOrWhiteSpace(user.Email))
                continue;

            var body = $"""
                Hello {user.FullName},

                {notification.Message}

                CityAssets Team
                """;

            try
            {
                await _emailSender.SendAsync(
                    user.Email,
                    notification.Title,
                    body,
                    ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send notification email to user {UserId}",
                    user.Id);
            }
        }
    }
}