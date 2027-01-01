using Synora.Domain.Enums;

namespace Synora.Domain.Entities;

public class User
{
    public long UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string UniversityId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public AccountStatus AccountStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public FaceRepresentation? FaceRepresentation { get; set; }
    public ICollection<CourseOffering> ManagedOfferings { get; set; } = [];
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
    public ICollection<Enrollment> Enrollments { get; set; } = [];
    public ICollection<Enrollment> ReviewedEnrollments { get; set; } = [];
    public ICollection<TaskItem> Tasks { get; set; } = [];
    public ICollection<Reminder> Reminders { get; set; } = [];
    public ICollection<Notification> Notifications { get; set; } = [];
    public ICollection<AiConversation> AiConversations { get; set; } = [];
    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = [];
    public ICollection<AttendanceRecord> ModifiedAttendanceRecords { get; set; } = [];
    public ICollection<AttendanceIncident> ReportedIncidents { get; set; } = [];
    public ICollection<AttendanceIncident> ResolvedIncidents { get; set; } = [];
}
