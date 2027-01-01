using Synora.Application.DTOs.Attendance;
using Synora.Domain.Entities;
using Synora.Domain.Enums;

namespace Synora.Infrastructure.Attendance;

internal static class AttendanceHelpers
{
    public static AttendanceStatus EvaluateCheckInStatus(
        DateTime sessionStartDatetime,
        DateTime checkInDatetime,
        int? offeringLateThresholdMinutes,
        int defaultLateThresholdMinutes)
    {
        var effectiveThreshold = offeringLateThresholdMinutes ?? defaultLateThresholdMinutes;
        var cutoff = sessionStartDatetime.AddMinutes(effectiveThreshold);
        return checkInDatetime <= cutoff ? AttendanceStatus.Present : AttendanceStatus.Late;
    }

    public static AttendanceStatisticsDto ComputeStatistics(IReadOnlyList<AttendanceRecord> records)
    {
        var total = records.Count;
        var present = records.Count(r => r.AttendanceStatus == AttendanceStatus.Present);
        var late = records.Count(r => r.AttendanceStatus == AttendanceStatus.Late);
        var absent = records.Count(r => r.AttendanceStatus == AttendanceStatus.Absent);
        var excused = records.Count(r => r.AttendanceStatus == AttendanceStatus.Excused);

        var attendancePct = total == 0
            ? 0m
            : Math.Round((decimal)(present + late + excused) / total * 100m, 2);

        var presenceValues = records
            .Where(r => r.PresencePercentage.HasValue)
            .Select(r => r.PresencePercentage!.Value)
            .ToList();

        decimal? avgPresence = presenceValues.Count == 0
            ? null
            : Math.Round(presenceValues.Average(), 2);

        return new AttendanceStatisticsDto(total, present, late, absent, excused, attendancePct, avgPresence);
    }

    public static AttendanceRecordDto ToDto(AttendanceRecord r) => new(
        r.AttendanceRecordId,
        r.SessionId,
        r.Session.OfferingId,
        r.Session.Offering.Course.CourseCode,
        r.Session.Offering.Course.CourseName,
        r.Session.Offering.Group,
        r.Session.SessionDate,
        r.StudentId,
        r.Student.UniversityId,
        $"{r.Student.FirstName} {r.Student.LastName}",
        r.AttendanceStatus,
        r.VerificationMethod,
        r.CheckInTime,
        r.PresencePercentage,
        r.ManuallyModifiedByUserId,
        r.ManuallyModifiedByUser is null
            ? null
            : $"{r.ManuallyModifiedByUser.FirstName} {r.ManuallyModifiedByUser.LastName}",
        r.ModificationReason,
        r.CreatedAt,
        r.UpdatedAt);

    public static AttendanceIncidentDto ToDto(AttendanceIncident i) => new(
        i.AttendanceAccidentId,
        i.SessionId,
        i.Session.OfferingId,
        i.Session.Offering.Course.CourseCode,
        i.Session.Offering.Course.CourseName,
        i.Session.Offering.Group,
        i.Session.SessionDate,
        i.StudentId,
        i.Student.UniversityId,
        $"{i.Student.FirstName} {i.Student.LastName}",
        i.IncidentType,
        i.Description,
        i.Status,
        i.ReportedAt,
        i.ResolvedBy,
        i.Resolver is null ? null : $"{i.Resolver.FirstName} {i.Resolver.LastName}",
        i.ResolvedAt,
        i.ResolutionNotes);
}
