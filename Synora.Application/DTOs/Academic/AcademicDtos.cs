using System.ComponentModel.DataAnnotations;
using Synora.Domain.Enums;

namespace Synora.Application.DTOs.Academic;

// ==================== Courses ====================

public sealed record CourseDto(
    long CourseId,
    string CourseCode,
    string CourseName,
    string? Description,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class CreateCourseRequestDto
{
    [Required, MaxLength(50)]
    public string CourseCode { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string CourseName { get; set; } = string.Empty;

    public string? Description { get; set; }
}

public sealed class UpdateCourseRequestDto
{
    [Required, MaxLength(50)]
    public string CourseCode { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string CourseName { get; set; } = string.Empty;

    public string? Description { get; set; }
}

public sealed class CourseQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public string? Search { get; set; }
}

// ==================== Course Offerings (Groups) ====================

public sealed record CourseOfferingDto(
    long OfferingId,
    long CourseId,
    string CourseCode,
    string CourseName,
    long ProfessorId,
    string ProfessorName,
    string AcademicYear,
    string Semester,
    string Group,
    string? Room,
    int? LateThresholdMinutes,
    OfferingStatus OfferingStatus,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class UpdateAttendancePolicyRequestDto
{
    [Range(0, 180)]
    public int? LateThresholdMinutes { get; set; }
}

public sealed class CreateCourseOfferingRequestDto
{
    [Required]
    public long CourseId { get; set; }

    [Required]
    public long ProfessorId { get; set; }

    [Required, MaxLength(20)]
    public string AcademicYear { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Semester { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Group { get; set; } = "1";

    [MaxLength(100)]
    public string? Room { get; set; }

    [Range(0, 180)]
    public int? LateThresholdMinutes { get; set; }

    public OfferingStatus OfferingStatus { get; set; } = OfferingStatus.Upcoming;
}

public sealed class UpdateCourseOfferingRequestDto
{
    [Required]
    public long ProfessorId { get; set; }

    [Required, MaxLength(20)]
    public string AcademicYear { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Semester { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Group { get; set; } = "1";

    [MaxLength(100)]
    public string? Room { get; set; }

    [Required]
    public OfferingStatus OfferingStatus { get; set; }
}

public sealed class CourseOfferingQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public long? CourseId { get; set; }
    public long? ProfessorId { get; set; }
    public string? AcademicYear { get; set; }
    public string? Semester { get; set; }
    public string? Group { get; set; }
    public OfferingStatus? Status { get; set; }
    public bool EnrolledOnly { get; set; }
}

public sealed record EnrolledStudentDto(
    long EnrollmentId,
    long StudentId,
    string UniversityId,
    string FirstName,
    string LastName,
    string Email,
    EnrollmentStatus EnrollmentStatus,
    DateTime RequestedAt,
    DateTime? ReviewedAt);

// ==================== Enrollments ====================

public sealed record EnrollmentDto(
    long EnrollmentId,
    long StudentId,
    string StudentName,
    string StudentUniversityId,
    long OfferingId,
    string CourseCode,
    string CourseName,
    string AcademicYear,
    string Semester,
    string Group,
    long? ReviewedBy,
    string? ReviewedByName,
    EnrollmentStatus EnrollmentStatus,
    DateTime RequestedAt,
    DateTime? ReviewedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class CreateEnrollmentRequestDto
{
    [Required]
    public long OfferingId { get; set; }
}

public sealed class EnrollmentQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public long? OfferingId { get; set; }
    public long? StudentId { get; set; }
    public EnrollmentStatus? Status { get; set; }
}

// ==================== Lecture Schedules ====================

public sealed record LectureScheduleDto(
    long ScheduleId,
    long OfferingId,
    string CourseCode,
    string CourseName,
    string Group,
    DayOfWeekValue DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Room,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveUntil,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class CreateLectureScheduleRequestDto
{
    [Required]
    public long OfferingId { get; set; }

    [Required]
    public DayOfWeekValue DayOfWeek { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    [MaxLength(100)]
    public string? Room { get; set; }

    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveUntil { get; set; }
}

public sealed class UpdateLectureScheduleRequestDto
{
    [Required]
    public DayOfWeekValue DayOfWeek { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    [MaxLength(100)]
    public string? Room { get; set; }

    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveUntil { get; set; }
}

// ==================== Lecture Sessions ====================

public sealed record LectureSessionDto(
    long SessionId,
    long? ScheduleId,
    long OfferingId,
    string CourseCode,
    string CourseName,
    string Group,
    DateOnly SessionDate,
    DateTime StartDatetime,
    DateTime EndDatetime,
    LectureSessionStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class CreateLectureSessionRequestDto
{
    public long? ScheduleId { get; set; }

    [Required]
    public long OfferingId { get; set; }

    [Required]
    public DateOnly SessionDate { get; set; }

    [Required]
    public DateTime StartDatetime { get; set; }

    [Required]
    public DateTime EndDatetime { get; set; }

    public LectureSessionStatus Status { get; set; } = LectureSessionStatus.Scheduled;
}

public sealed class UpdateLectureSessionRequestDto
{
    [Required]
    public DateOnly SessionDate { get; set; }

    [Required]
    public DateTime StartDatetime { get; set; }

    [Required]
    public DateTime EndDatetime { get; set; }

    [Required]
    public LectureSessionStatus Status { get; set; }
}

public sealed class UpdateLectureSessionStatusRequestDto
{
    [Required]
    public LectureSessionStatus Status { get; set; }
}

public sealed class GenerateLectureSessionsRequestDto
{
    [Required]
    public long ScheduleId { get; set; }

    [Required]
    public DateOnly FromDate { get; set; }

    [Required]
    public DateOnly ToDate { get; set; }
}

public sealed record GenerateLectureSessionsResultDto(
    int CreatedCount,
    int SkippedCount,
    IReadOnlyList<LectureSessionDto> CreatedSessions);

public sealed class LectureSessionQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public long? OfferingId { get; set; }
    public long? ScheduleId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public LectureSessionStatus? Status { get; set; }
}
