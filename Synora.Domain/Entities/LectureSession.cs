using Synora.Domain.Enums;

namespace Synora.Domain.Entities;

public class LectureSession
{
    public long SessionId { get; set; }
    public long? ScheduleId { get; set; }
    public long OfferingId { get; set; }
    public DateOnly SessionDate { get; set; }
    public DateTime StartDatetime { get; set; }
    public DateTime EndDatetime { get; set; }
    public LectureSessionStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public LectureSchedule? Schedule { get; set; }
    public CourseOffering Offering { get; set; } = null!;
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = [];
    public ICollection<AttendanceIncident> AttendanceIncidents { get; set; } = [];
    public ICollection<Reminder> Reminders { get; set; } = [];
}
