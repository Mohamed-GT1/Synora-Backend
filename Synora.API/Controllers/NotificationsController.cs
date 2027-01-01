using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Productivity;
using Synora.Application.Interfaces;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController(
    INotificationService notificationService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<NotificationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<NotificationDto>>> GetMyNotifications(
        [FromQuery] NotificationQueryParameters query,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await notificationService.GetMyNotificationsAsync(userId, query, cancellationToken));
    }

    [HttpGet("unread-count")]
    [ProducesResponseType(typeof(UnreadCountDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UnreadCountDto>> GetUnreadCount(CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await notificationService.GetUnreadCountAsync(userId, cancellationToken));
    }

    [HttpPatch("{id:long}/read")]
    [ProducesResponseType(typeof(NotificationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationDto>> MarkRead(long id, CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await notificationService.MarkReadAsync(id, userId, cancellationToken));
    }

    [HttpPatch("{id:long}/unread")]
    [ProducesResponseType(typeof(NotificationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NotificationDto>> MarkUnread(long id, CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await notificationService.MarkUnreadAsync(id, userId, cancellationToken));
    }

    [HttpPost("mark-all-read")]
    [ProducesResponseType(typeof(MarkAllNotificationsReadResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MarkAllNotificationsReadResultDto>> MarkAllRead(CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await notificationService.MarkAllReadAsync(userId, cancellationToken));
    }

    private long RequireCurrentUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAppException("Authenticated user identity is missing.");
}
