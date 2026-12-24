using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Operations;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>FR-22: the logged-in user's own notifications. Every role can use it.</summary>
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController(INotificationService service) : ApiControllerBase
{
    /// <summary>One page of your notifications, newest first.</summary>
    [HttpGet]
    public Task<PagedResult<NotificationDto>> List([FromQuery] NotificationQuery query, CancellationToken ct) =>
        service.ListAsync(query, User.GetUserId(), ct);

    /// <summary>How many notifications you have not read: the counter in the menu.</summary>
    [HttpGet("unread-count")]
    public async Task<UnreadCountDto> UnreadCount(CancellationToken ct) => new(await service.UnreadCountAsync(User.GetUserId(), ct));

    /// <summary>Mark one notification as read.</summary>
    /// <response code="404">No such notification, or it belongs to someone else.</response>
    [HttpPatch("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct)
    {
        var result = await service.MarkReadAsync(id, User.GetUserId(), ct);
        return result.IsSuccess ? NoContent() : ServiceProblem(result);
    }

    /// <summary>Mark all your notifications as read.</summary>
    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await service.MarkAllReadAsync(User.GetUserId(), ct);
        return NoContent();
    }
}
