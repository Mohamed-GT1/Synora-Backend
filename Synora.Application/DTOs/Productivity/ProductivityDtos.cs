using System.ComponentModel.DataAnnotations;
using Synora.Domain.Enums;
using DomainTaskStatus = Synora.Domain.Enums.TaskStatus;

namespace Synora.Application.DTOs.Productivity;

// ==================== Tasks ====================

public sealed record TaskItemDto(
    long TaskId,
    long StudentId,
    long? ParentTaskId,
    string Title,
    string? Description,
    TaskSourceType SourceType,
    TaskPriority Priority,
    DomainTaskStatus Status,
    DateTime? StartDate,
    DateTime? DueDate,
    int? EstimatedDuration,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    DateTime UpdatedAt,
    int SubTaskCount);

public sealed class CreateTaskRequestDto
{
    public long? ParentTaskId { get; set; }

    [Required, MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Description { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateTime? StartDate { get; set; }

    public DateTime? DueDate { get; set; }

    [Range(1, int.MaxValue)]
    public int? EstimatedDuration { get; set; }
}

public sealed class UpdateTaskRequestDto
{
    public long? ParentTaskId { get; set; }

    [Required, MaxLength(255)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Description { get; set; }

    [Required]
    public TaskPriority Priority { get; set; }

    [Required]
    public DomainTaskStatus Status { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? DueDate { get; set; }

    [Range(1, int.MaxValue)]
    public int? EstimatedDuration { get; set; }
}

public sealed class UpdateTaskStatusRequestDto
{
    [Required]
    public DomainTaskStatus Status { get; set; }
}

public sealed class UpdateTaskPriorityRequestDto
{
    [Required]
    public TaskPriority Priority { get; set; }
}

public sealed class TaskQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public DomainTaskStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public TaskSourceType? SourceType { get; set; }
    public long? ParentTaskId { get; set; }
    public bool TopLevelOnly { get; set; }
    public DateTime? DueFrom { get; set; }
    public DateTime? DueTo { get; set; }
    public bool Upcoming { get; set; }
    public bool Overdue { get; set; }
    public string? Search { get; set; }
    public string? SortBy { get; set; } = "dueDate";
    public string? SortDirection { get; set; } = "asc";
}

// ==================== Reminders ====================

public sealed record ReminderDto(
    long ReminderId,
    long StudentId,
    long? TaskId,
    string? TaskTitle,
    long? SessionId,
    DateOnly? SessionDate,
    DateTime? SessionStartDatetime,
    string? CourseCode,
    DateTime ReminderDatetime,
    ReminderStatus ReminderStatus,
    string? Title,
    string? Description,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class CreateReminderRequestDto
{
    public long? TaskId { get; set; }

    public long? SessionId { get; set; }

    [Required]
    public DateTime ReminderDatetime { get; set; }

    [MaxLength(255)]
    public string? Title { get; set; }

    [MaxLength(4000)]
    public string? Description { get; set; }
}

public sealed class UpdateReminderRequestDto
{
    public long? TaskId { get; set; }

    public long? SessionId { get; set; }

    [Required]
    public DateTime ReminderDatetime { get; set; }

    [MaxLength(255)]
    public string? Title { get; set; }

    [MaxLength(4000)]
    public string? Description { get; set; }
}

public sealed class ReminderQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public ReminderStatus? Status { get; set; }
    public long? TaskId { get; set; }
    public long? SessionId { get; set; }
    public bool StandaloneOnly { get; set; }
    public bool Upcoming { get; set; }
    public DateTime? FromDatetime { get; set; }
    public DateTime? ToDatetime { get; set; }
}

// ==================== Notifications ====================

public sealed record NotificationDto(
    long NotificationId,
    long UserId,
    long? ReminderId,
    NotificationType Type,
    string Title,
    string Message,
    bool IsRead,
    DateTime? SentAt,
    DateTime CreatedAt);

public sealed record UnreadCountDto(int UnreadCount);

public sealed record MarkAllNotificationsReadResultDto(int UpdatedCount);

public sealed class NotificationQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public NotificationType? Type { get; set; }
    public bool? IsRead { get; set; }
}
