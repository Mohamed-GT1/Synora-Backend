using Synora.Domain.Enums;

namespace Synora.Domain.Entities;

/// <summary>
/// Maps to the PostgreSQL "attendance_accident" table.
/// </summary>
public class AttendanceIncident
{
    public long AttendanceAccidentId { get; set; }
    public long SessionId { get; set; }
    public long StudentId { get; set; }
    public long? ResolvedBy { get; set; }
    public AttendanceIncidentType IncidentType { get; set; }
    public string? Description { get; set; }
    public AttendanceIncidentStatus Status { get; set; }
    public DateTime ReportedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? ResolutionNotes { get; set; }

    public LectureSession Session { get; set; } = null!;
    public User Student { get; set; } = null!;
    public User? Resolver { get; set; }
}
