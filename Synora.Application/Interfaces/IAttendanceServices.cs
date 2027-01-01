using Synora.Application.DTOs.Attendance;
using Synora.Application.DTOs.Common;
using Synora.Domain.Enums;

namespace Synora.Application.Interfaces;

public interface IFaceRegistrationService
{
    Task<FaceRegistrationStatusDto> GetStatusAsync(
        long targetUserId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<FaceRegistrationStatusDto> RegisterAsync(
        long userId,
        RegisterFaceRequestDto request,
        CancellationToken cancellationToken = default);
}

public interface IAttendanceService
{
    Task<AttendanceRecordDto> CheckInWithFaceAsync(
        long studentId,
        FaceCheckInRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AttendanceRecordDto> CreateManualAsync(
        CreateManualAttendanceRequestDto request,
        long modifierUserId,
        UserRole modifierRole,
        CancellationToken cancellationToken = default);

    Task<AttendanceRecordDto> CorrectAsync(
        long attendanceRecordId,
        CorrectAttendanceRequestDto request,
        long modifierUserId,
        UserRole modifierRole,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<AttendanceRecordDto>> GetMyRecordsAsync(
        long studentId,
        AttendanceQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceRecordDto>> GetBySessionAsync(
        long sessionId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<AttendanceRecordDto>> GetByOfferingAsync(
        long offeringId,
        AttendanceQueryParameters query,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<AttendanceStatisticsDto> GetMyStatisticsAsync(
        long studentId,
        long? offeringId,
        CancellationToken cancellationToken = default);

    Task<AttendanceStatisticsDto> GetOfferingStatisticsAsync(
        long offeringId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);
}

public interface IAttendanceIncidentService
{
    Task<AttendanceIncidentDto> ReportAsync(
        long studentId,
        CreateAttendanceIncidentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<AttendanceIncidentDto>> GetMyIncidentsAsync(
        long studentId,
        AttendanceIncidentQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<AttendanceIncidentDto>> GetPagedAsync(
        AttendanceIncidentQueryParameters query,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<AttendanceIncidentDto> GetByIdAsync(
        long incidentId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<AttendanceIncidentDto> MarkUnderReviewAsync(
        long incidentId,
        long reviewerId,
        UserRole reviewerRole,
        CancellationToken cancellationToken = default);

    Task<AttendanceIncidentDto> ResolveAsync(
        long incidentId,
        ResolveAttendanceIncidentRequestDto request,
        long reviewerId,
        UserRole reviewerRole,
        CancellationToken cancellationToken = default);

    Task<AttendanceIncidentDto> RejectAsync(
        long incidentId,
        ReviewAttendanceIncidentRequestDto request,
        long reviewerId,
        UserRole reviewerRole,
        CancellationToken cancellationToken = default);
}
