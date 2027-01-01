using Synora.Application.DTOs.Academic;
using Synora.Application.DTOs.Common;
using Synora.Domain.Enums;

namespace Synora.Application.Interfaces;

public interface ICourseService
{
    Task<PagedResultDto<CourseDto>> GetPagedAsync(CourseQueryParameters query, CancellationToken cancellationToken = default);
    Task<CourseDto> GetByIdAsync(long courseId, CancellationToken cancellationToken = default);
    Task<CourseDto> CreateAsync(CreateCourseRequestDto request, CancellationToken cancellationToken = default);
    Task<CourseDto> UpdateAsync(long courseId, UpdateCourseRequestDto request, CancellationToken cancellationToken = default);
}

public interface ICourseOfferingService
{
    Task<PagedResultDto<CourseOfferingDto>> GetPagedAsync(
        CourseOfferingQueryParameters query,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<CourseOfferingDto> GetByIdAsync(
        long offeringId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EnrolledStudentDto>> GetEnrolledStudentsAsync(
        long offeringId,
        EnrollmentStatus? statusFilter,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<CourseOfferingDto> CreateAsync(CreateCourseOfferingRequestDto request, CancellationToken cancellationToken = default);
    Task<CourseOfferingDto> UpdateAsync(long offeringId, UpdateCourseOfferingRequestDto request, CancellationToken cancellationToken = default);
    Task<CourseOfferingDto> UpdateAttendancePolicyAsync(
        long offeringId,
        UpdateAttendancePolicyRequestDto request,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);
}

public interface IEnrollmentService
{
    Task<EnrollmentDto> RequestEnrollmentAsync(
        long studentId,
        CreateEnrollmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<EnrollmentDto>> GetMyEnrollmentsAsync(
        long studentId,
        int page,
        int pageSize,
        EnrollmentStatus? status,
        CancellationToken cancellationToken = default);

    Task<EnrollmentDto> WithdrawAsync(
        long enrollmentId,
        long studentId,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<EnrollmentDto>> GetPagedAsync(
        EnrollmentQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<EnrollmentDto> GetByIdAsync(
        long enrollmentId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<EnrollmentDto> ApproveAsync(
        long enrollmentId,
        long adminUserId,
        CancellationToken cancellationToken = default);

    Task<EnrollmentDto> RejectAsync(
        long enrollmentId,
        long adminUserId,
        CancellationToken cancellationToken = default);
}

public interface ILectureScheduleService
{
    Task<IReadOnlyList<LectureScheduleDto>> GetAsync(
        long? offeringId,
        DayOfWeekValue? dayOfWeek,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<LectureScheduleDto> GetByIdAsync(
        long scheduleId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<LectureScheduleDto> CreateAsync(CreateLectureScheduleRequestDto request, CancellationToken cancellationToken = default);
    Task<LectureScheduleDto> UpdateAsync(long scheduleId, UpdateLectureScheduleRequestDto request, CancellationToken cancellationToken = default);
    Task DeleteAsync(long scheduleId, CancellationToken cancellationToken = default);
}

public interface ILectureSessionService
{
    Task<PagedResultDto<LectureSessionDto>> GetPagedAsync(
        LectureSessionQueryParameters query,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<LectureSessionDto> GetByIdAsync(
        long sessionId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<LectureSessionDto> CreateAsync(
        CreateLectureSessionRequestDto request,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<LectureSessionDto> UpdateAsync(
        long sessionId,
        UpdateLectureSessionRequestDto request,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<LectureSessionDto> UpdateStatusAsync(
        long sessionId,
        LectureSessionStatus status,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);

    Task<GenerateLectureSessionsResultDto> GenerateFromScheduleAsync(
        GenerateLectureSessionsRequestDto request,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default);
}
