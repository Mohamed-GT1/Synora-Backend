using Synora.Domain.Enums;

namespace Synora.Domain.Entities;

public class AttendanceRecord
{
    public long AttendanceRecordId { get; set; }
    public long SessionId { get; set; }
    public long StudentId { get; set; }
    public long? ManuallyModifiedByUserId { get; set; }
    public AttendanceStatus AttendanceStatus { get; set; }
    public VerificationMethod VerificationMethod { get; set; }
    public DateTime? CheckInTime { get; set; }
    public decimal? PresencePercentage { get; set; }
    public string? ModificationReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public LectureSession Session { get; set; } = null!;
    public User Student { get; set; } = null!;
    public User? ManuallyModifiedByUser { get; set; }
}
