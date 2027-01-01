using Synora.Domain.Enums;
using DomainTaskStatus = Synora.Domain.Enums.TaskStatus;

namespace Synora.Domain.Entities;

/// <summary>
/// Maps to the PostgreSQL "task" table. Named TaskItem in C# to avoid conflicts with System.Threading.Tasks.Task.
/// </summary>
public class TaskItem
{
    public long TaskId { get; set; }
    public long StudentId { get; set; }
    public long? ParentTaskId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskSourceType SourceType { get; set; }
    public TaskPriority Priority { get; set; }
    public DomainTaskStatus Status { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public int? EstimatedDuration { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User Student { get; set; } = null!;
    public TaskItem? ParentTask { get; set; }
    public ICollection<TaskItem> SubTasks { get; set; } = [];
    public ICollection<Reminder> Reminders { get; set; } = [];
}
