using Synora.Domain.Enums;

namespace Synora.Domain.Entities;

public class Reminder
{
    public long ReminderId { get; set; }
    public long StudentId { get; set; }
    public long? TaskId { get; set; }
    public long? SessionId { get; set; }
    public DateTime ReminderDatetime { get; set; }
    public ReminderStatus ReminderStatus { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User Student { get; set; } = null!;
    public TaskItem? Task { get; set; }
    public LectureSession? Session { get; set; }
    public ICollection<Notification> Notifications { get; set; } = [];
}
