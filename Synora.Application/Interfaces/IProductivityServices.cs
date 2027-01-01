using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Productivity;
using Synora.Domain.Enums;
using DomainTaskStatus = Synora.Domain.Enums.TaskStatus;

namespace Synora.Application.Interfaces;

public interface ITaskService
{
    Task<TaskItemDto> CreateAsync(
        long studentId,
        CreateTaskRequestDto request,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<TaskItemDto>> GetMyTasksAsync(
        long studentId,
        TaskQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<TaskItemDto> GetByIdAsync(
        long taskId,
        long currentUserId,
        CancellationToken cancellationToken = default);

    Task<TaskItemDto> UpdateAsync(
        long taskId,
        long currentUserId,
        UpdateTaskRequestDto request,
        CancellationToken cancellationToken = default);

    Task<TaskItemDto> UpdateStatusAsync(
        long taskId,
        long currentUserId,
        DomainTaskStatus status,
        CancellationToken cancellationToken = default);

    Task<TaskItemDto> UpdatePriorityAsync(
        long taskId,
        long currentUserId,
        TaskPriority priority,
        CancellationToken cancellationToken = default);

    Task<TaskItemDto> CancelAsync(
        long taskId,
        long currentUserId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        long taskId,
        long currentUserId,
        CancellationToken cancellationToken = default);
}

public interface IReminderService
{
    Task<ReminderDto> CreateAsync(
        long studentId,
        CreateReminderRequestDto request,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<ReminderDto>> GetMyRemindersAsync(
        long studentId,
        ReminderQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<ReminderDto> GetByIdAsync(
        long reminderId,
        long currentUserId,
        CancellationToken cancellationToken = default);

    Task<ReminderDto> UpdateAsync(
        long reminderId,
        long currentUserId,
        UpdateReminderRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ReminderDto> CancelAsync(
        long reminderId,
        long currentUserId,
        CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<PagedResultDto<NotificationDto>> GetMyNotificationsAsync(
        long userId,
        NotificationQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<UnreadCountDto> GetUnreadCountAsync(
        long userId,
        CancellationToken cancellationToken = default);

    Task<NotificationDto> MarkReadAsync(
        long notificationId,
        long userId,
        CancellationToken cancellationToken = default);

    Task<NotificationDto> MarkUnreadAsync(
        long notificationId,
        long userId,
        CancellationToken cancellationToken = default);

    Task<MarkAllNotificationsReadResultDto> MarkAllReadAsync(
        long userId,
        CancellationToken cancellationToken = default);
}
