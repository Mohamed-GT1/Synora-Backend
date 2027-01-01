using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Synora.Application.DTOs.Attendance;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Attendance;

public sealed class AttendanceService(
    AppDbContext dbContext,
    IFaceRecognitionClient faceRecognitionClient,
    IDateTimeProvider dateTimeProvider,
    IOptions<AttendanceOptions> options) : IAttendanceService
{
    private readonly AttendanceOptions _options = options.Value;

    public async Task<AttendanceRecordDto> CheckInWithFaceAsync(
        long studentId,
        FaceCheckInRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var student = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == studentId, cancellationToken)
            ?? throw new NotFoundException($"Student with ID {studentId} was not found.");

        if (student.AccountStatus != AccountStatus.Active)
            throw new ForbiddenException("Only active accounts can record attendance.");

        var session = await dbContext.LectureSessions
            .Include(s => s.Offering)
            .FirstOrDefaultAsync(s => s.SessionId == request.SessionId, cancellationToken)
            ?? throw new NotFoundException($"Lecture session with ID {request.SessionId} was not found.");

        if (session.Status != LectureSessionStatus.InProgress)
        {
            throw new ConflictException(
                $"Face-based attendance is allowed only when the lecture session is InProgress. Current status: {session.Status}.");
        }

        var isEnrolled = await dbContext.Enrollments.AnyAsync(e =>
            e.OfferingId == session.OfferingId &&
            e.StudentId == studentId &&
            e.EnrollmentStatus == EnrollmentStatus.Approved, cancellationToken);

        if (!isEnrolled)
            throw new ForbiddenException("You are not enrolled in this course group.");

        var duplicateExists = await dbContext.AttendanceRecords.AnyAsync(r =>
            r.SessionId == request.SessionId && r.StudentId == studentId, cancellationToken);

        if (duplicateExists)
            throw new ConflictException("Attendance has already been recorded for this session.");

        var faceRep = await dbContext.FaceRepresentations
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.UserId == studentId, cancellationToken);

        if (faceRep is null || FaceRegistrationService.IsPlaceholderEmbedding(faceRep.FaceEmbeddings))
        {
            throw new BadRequestException("No valid facial representation is registered for this student.");
        }

        var verification = await faceRecognitionClient.VerifyAsync(
            studentId,
            faceRep.FaceEmbeddings,
            request.VerificationPayload,
            cancellationToken);

        if (!verification.IsMatch)
        {
            throw new UnauthorizedAppException("Facial verification failed.");
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var status = AttendanceHelpers.EvaluateCheckInStatus(
            session.StartDatetime,
            now,
            session.Offering.LateThresholdMinutes,
            _options.DefaultLateThresholdMinutes);

        decimal? presencePct = status == AttendanceStatus.Present
            ? 100.00m
            : _options.DefaultLatePresencePercentage;

        var record = new AttendanceRecord
        {
            SessionId = request.SessionId,
            StudentId = studentId,
            AttendanceStatus = status,
            VerificationMethod = VerificationMethod.FaceRecognition,
            CheckInTime = now,
            PresencePercentage = presencePct,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.AttendanceRecords.Add(record);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(record.AttendanceRecordId, cancellationToken);
    }

    public async Task<AttendanceRecordDto> CreateManualAsync(
        CreateManualAttendanceRequestDto request,
        long modifierUserId,
        UserRole modifierRole,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.AttendanceStatus))
            throw new BadRequestException("Invalid attendance status.");

        if (string.IsNullOrWhiteSpace(request.ModificationReason))
            throw new BadRequestException("A modification reason is required for manual attendance records.");

        var session = await dbContext.LectureSessions
            .Include(s => s.Offering)
            .FirstOrDefaultAsync(s => s.SessionId == request.SessionId, cancellationToken)
            ?? throw new NotFoundException($"Lecture session with ID {request.SessionId} was not found.");

        if (modifierRole == UserRole.Professor && session.Offering.ProfessorId != modifierUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        var isEnrolled = await dbContext.Enrollments.AnyAsync(e =>
            e.OfferingId == session.OfferingId &&
            e.StudentId == request.StudentId &&
            e.EnrollmentStatus == EnrollmentStatus.Approved, cancellationToken);

        if (!isEnrolled)
            throw new BadRequestException("Student is not enrolled in this course group.");

        var duplicateExists = await dbContext.AttendanceRecords.AnyAsync(r =>
            r.SessionId == request.SessionId && r.StudentId == request.StudentId, cancellationToken);

        if (duplicateExists)
            throw new ConflictException("An attendance record already exists for this student and session.");

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var record = new AttendanceRecord
        {
            SessionId = request.SessionId,
            StudentId = request.StudentId,
            ManuallyModifiedByUserId = modifierUserId,
            AttendanceStatus = request.AttendanceStatus,
            VerificationMethod = VerificationMethod.Manual,
            CheckInTime = request.CheckInTime.HasValue
                ? DateTime.SpecifyKind(request.CheckInTime.Value, DateTimeKind.Unspecified)
                : null,
            PresencePercentage = request.PresencePercentage,
            ModificationReason = request.ModificationReason.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.AttendanceRecords.Add(record);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(record.AttendanceRecordId, cancellationToken);
    }

    public async Task<AttendanceRecordDto> CorrectAsync(
        long attendanceRecordId,
        CorrectAttendanceRequestDto request,
        long modifierUserId,
        UserRole modifierRole,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.AttendanceStatus))
            throw new BadRequestException("Invalid attendance status.");

        if (string.IsNullOrWhiteSpace(request.ModificationReason))
            throw new BadRequestException("A modification reason is required for manual attendance corrections.");

        var record = await dbContext.AttendanceRecords
            .Include(r => r.Session).ThenInclude(s => s.Offering)
            .FirstOrDefaultAsync(r => r.AttendanceRecordId == attendanceRecordId, cancellationToken)
            ?? throw new NotFoundException($"Attendance record with ID {attendanceRecordId} was not found.");

        if (modifierRole == UserRole.Professor && record.Session.Offering.ProfessorId != modifierUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        record.AttendanceStatus = request.AttendanceStatus;
        record.VerificationMethod = VerificationMethod.Manual;
        record.ManuallyModifiedByUserId = modifierUserId;
        record.ModificationReason = request.ModificationReason.Trim();
        record.PresencePercentage = request.PresencePercentage;
        if (request.CheckInTime.HasValue)
        {
            record.CheckInTime = DateTime.SpecifyKind(request.CheckInTime.Value, DateTimeKind.Unspecified);
        }
        record.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadDtoAsync(record.AttendanceRecordId, cancellationToken);
    }

    public async Task<PagedResultDto<AttendanceRecordDto>> GetMyRecordsAsync(
        long studentId,
        AttendanceQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var q = BaseQuery().Where(r => r.StudentId == studentId);

        if (query.OfferingId.HasValue)
            q = q.Where(r => r.Session.OfferingId == query.OfferingId.Value);
        if (query.SessionId.HasValue)
            q = q.Where(r => r.SessionId == query.SessionId.Value);
        if (query.Status.HasValue)
            q = q.Where(r => r.AttendanceStatus == query.Status.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(r => r.Session.StartDatetime)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<AttendanceRecordDto>(
            items.Select(AttendanceHelpers.ToDto).ToList(),
            query.Page,
            query.PageSize,
            total);
    }

    public async Task<IReadOnlyList<AttendanceRecordDto>> GetBySessionAsync(
        long sessionId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var session = await dbContext.LectureSessions
            .AsNoTracking()
            .Include(s => s.Offering)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId, cancellationToken)
            ?? throw new NotFoundException($"Lecture session with ID {sessionId} was not found.");

        if (currentUserRole == UserRole.Professor && session.Offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        var items = await BaseQuery()
            .Where(r => r.SessionId == sessionId)
            .OrderBy(r => r.Student.LastName)
            .ThenBy(r => r.Student.FirstName)
            .ToListAsync(cancellationToken);

        return items.Select(AttendanceHelpers.ToDto).ToList();
    }

    public async Task<PagedResultDto<AttendanceRecordDto>> GetByOfferingAsync(
        long offeringId,
        AttendanceQueryParameters query,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var offering = await dbContext.CourseOfferings
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OfferingId == offeringId, cancellationToken)
            ?? throw new NotFoundException($"Course offering with ID {offeringId} was not found.");

        if (currentUserRole == UserRole.Professor && offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        var q = BaseQuery().Where(r => r.Session.OfferingId == offeringId);

        if (query.SessionId.HasValue)
            q = q.Where(r => r.SessionId == query.SessionId.Value);
        if (query.Status.HasValue)
            q = q.Where(r => r.AttendanceStatus == query.Status.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(r => r.Session.StartDatetime)
            .ThenBy(r => r.Student.LastName)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<AttendanceRecordDto>(
            items.Select(AttendanceHelpers.ToDto).ToList(),
            query.Page,
            query.PageSize,
            total);
    }

    public async Task<AttendanceStatisticsDto> GetMyStatisticsAsync(
        long studentId,
        long? offeringId,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.StudentId == studentId);

        if (offeringId.HasValue)
            q = q.Where(r => r.Session.OfferingId == offeringId.Value);

        var records = await q.ToListAsync(cancellationToken);
        return AttendanceHelpers.ComputeStatistics(records);
    }

    public async Task<AttendanceStatisticsDto> GetOfferingStatisticsAsync(
        long offeringId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var offering = await dbContext.CourseOfferings
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OfferingId == offeringId, cancellationToken)
            ?? throw new NotFoundException($"Course offering with ID {offeringId} was not found.");

        if (currentUserRole == UserRole.Professor && offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        var records = await dbContext.AttendanceRecords
            .AsNoTracking()
            .Where(r => r.Session.OfferingId == offeringId)
            .ToListAsync(cancellationToken);

        return AttendanceHelpers.ComputeStatistics(records);
    }

    private IQueryable<AttendanceRecord> BaseQuery() =>
        dbContext.AttendanceRecords
            .AsNoTracking()
            .Include(r => r.Student)
            .Include(r => r.ManuallyModifiedByUser)
            .Include(r => r.Session).ThenInclude(s => s.Offering).ThenInclude(o => o.Course);

    private async Task<AttendanceRecordDto> LoadDtoAsync(long recordId, CancellationToken cancellationToken)
    {
        var loaded = await BaseQuery()
            .FirstAsync(r => r.AttendanceRecordId == recordId, cancellationToken);
        return AttendanceHelpers.ToDto(loaded);
    }
}
