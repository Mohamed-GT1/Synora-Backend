using Synora.Application.DTOs.Academic;
using Synora.Domain.Entities;
using Synora.Domain.Enums;

namespace Synora.Infrastructure.Academic;

internal static class AcademicHelpers
{
    public static DateTime ToUnspecified(DateTime dt) =>
        DateTime.SpecifyKind(dt.Kind == DateTimeKind.Utc ? dt : dt, DateTimeKind.Unspecified);

    public static DayOfWeekValue ToDayOfWeekValue(DayOfWeek day) => (DayOfWeekValue)((int)day + 1);

    public static bool DateRangesOverlap(
        DateOnly? fromA, DateOnly? untilA,
        DateOnly? fromB, DateOnly? untilB)
    {
        var startA = fromA ?? DateOnly.MinValue;
        var endA = untilA ?? DateOnly.MaxValue;
        var startB = fromB ?? DateOnly.MinValue;
        var endB = untilB ?? DateOnly.MaxValue;
        return startA <= endB && startB <= endA;
    }

    public static CourseDto ToDto(Course c) => new(
        c.CourseId, c.CourseCode, c.CourseName, c.Description, c.CreatedAt, c.UpdatedAt);

    public static CourseOfferingDto ToDto(CourseOffering o) => new(
        o.OfferingId,
        o.CourseId,
        o.Course.CourseCode,
        o.Course.CourseName,
        o.ProfessorId,
        $"{o.Professor.FirstName} {o.Professor.LastName}",
        o.AcademicYear,
        o.Semester,
        o.Group,
        o.Room,
        o.LateThresholdMinutes,
        o.OfferingStatus,
        o.CreatedAt,
        o.UpdatedAt);

    public static EnrollmentDto ToDto(Enrollment e) => new(
        e.EnrollmentId,
        e.StudentId,
        $"{e.Student.FirstName} {e.Student.LastName}",
        e.Student.UniversityId,
        e.OfferingId,
        e.Offering.Course.CourseCode,
        e.Offering.Course.CourseName,
        e.Offering.AcademicYear,
        e.Offering.Semester,
        e.Offering.Group,
        e.ReviewedBy,
        e.Reviewer is null ? null : $"{e.Reviewer.FirstName} {e.Reviewer.LastName}",
        e.EnrollmentStatus,
        e.RequestedAt,
        e.ReviewedAt,
        e.CreatedAt,
        e.UpdatedAt);

    public static LectureScheduleDto ToDto(LectureSchedule s) => new(
        s.ScheduleId,
        s.OfferingId,
        s.Offering.Course.CourseCode,
        s.Offering.Course.CourseName,
        s.Offering.Group,
        s.DayOfWeek,
        s.StartTime,
        s.EndTime,
        s.Room,
        s.EffectiveFrom,
        s.EffectiveUntil,
        s.CreatedAt,
        s.UpdatedAt);

    public static LectureSessionDto ToDto(LectureSession s) => new(
        s.SessionId,
        s.ScheduleId,
        s.OfferingId,
        s.Offering.Course.CourseCode,
        s.Offering.Course.CourseName,
        s.Offering.Group,
        s.SessionDate,
        s.StartDatetime,
        s.EndDatetime,
        s.Status,
        s.CreatedAt,
        s.UpdatedAt);
}
