using System.ComponentModel.DataAnnotations;
using Synora.Domain.Enums;

namespace Synora.Application.DTOs.Attendance;

// ==================== Face Registration ====================

public sealed record FaceRegistrationStatusDto(
    long UserId,
    bool HasRegisteredFace,
    DateTime? UpdatedAt);

/// <summary>
/// Placeholder request used to register a face through IFaceRecognitionClient
/// once the external AI contract is provided.
/// </summary>
public sealed class RegisterFaceRequestDto
{
    public string? Payload { get; set; }
}

// ==================== Attendance Records ====================

public sealed record AttendanceRecordDto(
    long AttendanceRecordId,
    long SessionId,
    long OfferingId,
    string CourseCode,
    string CourseName,
    string Group,
    DateOnly SessionDate,
    long StudentId,
    string StudentUniversityId,
    string StudentName,
    AttendanceStatus AttendanceStatus,
    VerificationMethod VerificationMethod,
    DateTime? CheckInTime,
    decimal? PresencePercentage,
    long? ManuallyModifiedByUserId,
    string? ManuallyModifiedByName,
    string? ModificationReason,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record AttendanceStatisticsDto(
    int TotalRecords,
    int PresentCount,
    int LateCount,
    int AbsentCount,
    int ExcusedCount,
    decimal AttendancePercentage,
    decimal? AveragePresencePercentage);

public sealed class FaceCheckInRequestDto
{
    [Required]
    public long SessionId { get; set; }

    /// <summary>
    /// Optional opaque payload forwarded to IFaceRecognitionClient once the AI contract is agreed.
    /// </summary>
    public string? VerificationPayload { get; set; }
}

public sealed class CreateManualAttendanceRequestDto
{
    [Required]
    public long SessionId { get; set; }

    [Required]
    public long StudentId { get; set; }

    [Required]
    public AttendanceStatus AttendanceStatus { get; set; }

    public DateTime? CheckInTime { get; set; }

    [Range(0, 100)]
    public decimal? PresencePercentage { get; set; }

    [Required, MinLength(3), MaxLength(1000)]
    public string ModificationReason { get; set; } = string.Empty;
}

public sealed class CorrectAttendanceRequestDto
{
    [Required]
    public AttendanceStatus AttendanceStatus { get; set; }

    public DateTime? CheckInTime { get; set; }

    [Range(0, 100)]
    public decimal? PresencePercentage { get; set; }

    [Required, MinLength(3), MaxLength(1000)]
    public string ModificationReason { get; set; } = string.Empty;
}

public sealed class AttendanceQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public long? OfferingId { get; set; }
    public long? SessionId { get; set; }
    public AttendanceStatus? Status { get; set; }
}

// ==================== Attendance Incidents ====================

public sealed record AttendanceIncidentDto(
    long AttendanceAccidentId,
    long SessionId,
    long OfferingId,
    string CourseCode,
    string CourseName,
    string Group,
    DateOnly SessionDate,
    long StudentId,
    string StudentUniversityId,
    string StudentName,
    AttendanceIncidentType IncidentType,
    string? Description,
    AttendanceIncidentStatus Status,
    DateTime ReportedAt,
    long? ResolvedBy,
    string? ResolvedByName,
    DateTime? ResolvedAt,
    string? ResolutionNotes);

public sealed class CreateAttendanceIncidentRequestDto
{
    [Required]
    public long SessionId { get; set; }

    [Required]
    public AttendanceIncidentType IncidentType { get; set; }

    [MaxLength(2000)]
    public string? Description { get; set; }
}

public sealed class ReviewAttendanceIncidentRequestDto
{
    [MaxLength(2000)]
    public string? ResolutionNotes { get; set; }
}

public sealed class ResolveAttendanceIncidentRequestDto
{
    [MaxLength(2000)]
    public string? ResolutionNotes { get; set; }

    /// <summary>
    /// Optional explicit attendance correction performed atomically in the same transaction
    /// only when explicitly requested by the authorized reviewer.
    /// </summary>
    public IncidentAttendanceCorrectionDto? AttendanceCorrection { get; set; }
}

public sealed class IncidentAttendanceCorrectionDto
{
    [Required]
    public AttendanceStatus AttendanceStatus { get; set; }

    public DateTime? CheckInTime { get; set; }

    [Range(0, 100)]
    public decimal? PresencePercentage { get; set; }

    [Required, MinLength(3), MaxLength(1000)]
    public string ModificationReason { get; set; } = string.Empty;
}

public sealed class AttendanceIncidentQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public long? OfferingId { get; set; }
    public long? SessionId { get; set; }
    public AttendanceIncidentStatus? Status { get; set; }
    public AttendanceIncidentType? IncidentType { get; set; }
}
