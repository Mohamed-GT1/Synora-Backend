using Synora.Domain.Enums;

namespace Synora.Domain.Entities;

public class CourseOffering
{
    public long OfferingId { get; set; }
    public long CourseId { get; set; }
    public long ProfessorId { get; set; }
    public string AcademicYear { get; set; } = string.Empty;
    public string Semester { get; set; } = string.Empty;
    public string Group { get; set; } = "1";
    public string? Room { get; set; }
    public int? LateThresholdMinutes { get; set; }
    public OfferingStatus OfferingStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Course Course { get; set; } = null!;
    public User Professor { get; set; } = null!;
    public ICollection<Enrollment> Enrollments { get; set; } = [];
    public ICollection<LectureSchedule> LectureSchedules { get; set; } = [];
    public ICollection<LectureSession> LectureSessions { get; set; } = [];
}
