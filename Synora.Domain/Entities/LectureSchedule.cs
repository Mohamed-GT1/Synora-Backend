using Synora.Domain.Enums;

namespace Synora.Domain.Entities;

public class LectureSchedule
{
    public long ScheduleId { get; set; }
    public long OfferingId { get; set; }
    public DayOfWeekValue DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Room { get; set; }
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveUntil { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public CourseOffering Offering { get; set; } = null!;
    public ICollection<LectureSession> LectureSessions { get; set; } = [];
}
