using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Productivity;
using Synora.Application.Interfaces;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Productivity;

public sealed class NotificationService(AppDbContext dbContext) : INotificationService
{
    public async Task<PagedResultDto<NotificationDto>> GetMyNotificationsAsync(
        long userId,
        NotificationQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (query.Type.HasValue)
            q = q.Where(n => n.Type == query.Type.Value);

        if (query.IsRead.HasValue)
            q = q.Where(n => n.IsRead == query.IsRead.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.NotificationId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<NotificationDto>(
            items.Select(ProductivityHelpers.ToDto).ToList(),
            query.Page,
            query.PageSize,
            total);
    }

    public async Task<UnreadCountDto> GetUnreadCountAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        var count = await dbContext.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);

        return new UnreadCountDto(count);
    }

    public Task<NotificationDto> MarkReadAsync(
        long notificationId,
        long userId,
        CancellationToken cancellationToken = default)
    {
        return SetReadStateAsync(notificationId, userId, isRead: true, cancellationToken);
    }

    public Task<NotificationDto> MarkUnreadAsync(
        long notificationId,
        long userId,
        CancellationToken cancellationToken = default)
    {
        return SetReadStateAsync(notificationId, userId, isRead: false, cancellationToken);
    }

    public async Task<MarkAllNotificationsReadResultDto> MarkAllReadAsync(
        long userId,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(n => n.IsRead, true),
                cancellationToken);

        return new MarkAllNotificationsReadResultDto(updated);
    }

    private async Task<NotificationDto> SetReadStateAsync(
        long notificationId,
        long userId,
        bool isRead,
        CancellationToken cancellationToken)
    {
        var notification = await dbContext.Notifications
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId, cancellationToken)
            ?? throw new NotFoundException($"Notification with ID {notificationId} was not found.");

        if (notification.UserId != userId)
            throw new ForbiddenException("You can only modify your own notifications.");

        if (notification.IsRead != isRead)
        {
            notification.IsRead = isRead;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return ProductivityHelpers.ToDto(notification);
    }
}
