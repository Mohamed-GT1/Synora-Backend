using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Academic;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Academic;

public sealed class LectureSessionService(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : ILectureSessionService
{
    public async Task<PagedResultDto<LectureSessionDto>> GetPagedAsync(
        LectureSessionQueryParameters query,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.LectureSessions
            .AsNoTracking()
            .Include(s => s.Offering).ThenInclude(o => o.Course)
            .AsQueryable();

        if (currentUserRole == UserRole.Professor)
        {
            q = q.Where(s => s.Offering.ProfessorId == currentUserId);
        }
        else if (currentUserRole == UserRole.Student)
        {
            q = q.Where(s => s.Offering.Enrollments.Any(e =>
                e.StudentId == currentUserId && e.EnrollmentStatus == EnrollmentStatus.Approved));
        }

        if (query.OfferingId.HasValue)
            q = q.Where(s => s.OfferingId == query.OfferingId.Value);

        if (query.ScheduleId.HasValue)
            q = q.Where(s => s.ScheduleId == query.ScheduleId.Value);

        if (query.FromDate.HasValue)
            q = q.Where(s => s.SessionDate >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            q = q.Where(s => s.SessionDate <= query.ToDate.Value);

        if (query.Status.HasValue)
            q = q.Where(s => s.Status == query.Status.Value);

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderByDescending(s => s.StartDatetime)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<LectureSessionDto>(
            items.Select(AcademicHelpers.ToDto).ToList(),
            query.Page,
            query.PageSize,
            total);
    }

    public async Task<LectureSessionDto> GetByIdAsync(
        long sessionId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var session = await dbContext.LectureSessions
            .AsNoTracking()
            .Include(s => s.Offering).ThenInclude(o => o.Course)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId, cancellationToken)
            ?? throw new NotFoundException($"Lecture session with ID {sessionId} was not found.");

        if (currentUserRole == UserRole.Professor && session.Offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        if (currentUserRole == UserRole.Student)
        {
            var enrolled = await dbContext.Enrollments.AnyAsync(e =>
                e.OfferingId == session.OfferingId &&
                e.StudentId == currentUserId &&
                e.EnrollmentStatus == EnrollmentStatus.Approved, cancellationToken);
            if (!enrolled)
                throw new ForbiddenException("You are not enrolled in this course group.");
        }

        return AcademicHelpers.ToDto(session);
    }

    public async Task<LectureSessionDto> CreateAsync(
        CreateLectureSessionRequestDto request,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Status))
            throw new BadRequestException("Invalid lecture session status.");

        var start = AcademicHelpers.ToUnspecified(request.StartDatetime);
        var end = AcademicHelpers.ToUnspecified(request.EndDatetime);
        if (end <= start)
            throw new BadRequestException("Session end datetime must be after start datetime.");

        var offering = await dbContext.CourseOfferings.AsNoTracking()
            .FirstOrDefaultAsync(o => o.OfferingId == request.OfferingId, cancellationToken)
            ?? throw new NotFoundException($"Course offering with ID {request.OfferingId} was not found.");

        if (currentUserRole == UserRole.Professor && offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        if (request.ScheduleId.HasValue)
        {
            var schedule = await dbContext.LectureSchedules.AsNoTracking()
                .FirstOrDefaultAsync(s => s.ScheduleId == request.ScheduleId.Value, cancellationToken)
                ?? throw new NotFoundException($"Lecture schedule with ID {request.ScheduleId.Value} was not found.");

            if (schedule.OfferingId != request.OfferingId)
                throw new BadRequestException("Schedule does not belong to the specified course offering.");
        }

        await EnsureNoDuplicateOrOverlapAsync(request.OfferingId, start, end, excludeSessionId: null, cancellationToken);

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var session = new LectureSession
        {
            ScheduleId = request.ScheduleId,
            OfferingId = request.OfferingId,
            SessionDate = request.SessionDate,
            StartDatetime = start,
            EndDatetime = end,
            Status = request.Status,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.LectureSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(session.SessionId, cancellationToken);
    }

    public async Task<LectureSessionDto> UpdateAsync(
        long sessionId,
        UpdateLectureSessionRequestDto request,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Status))
            throw new BadRequestException("Invalid lecture session status.");

        var start = AcademicHelpers.ToUnspecified(request.StartDatetime);
        var end = AcademicHelpers.ToUnspecified(request.EndDatetime);
        if (end <= start)
            throw new BadRequestException("Session end datetime must be after start datetime.");

        var session = await dbContext.LectureSessions
            .Include(s => s.Offering)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId, cancellationToken)
            ?? throw new NotFoundException($"Lecture session with ID {sessionId} was not found.");

        if (currentUserRole == UserRole.Professor && session.Offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        await EnsureNoDuplicateOrOverlapAsync(session.OfferingId, start, end, excludeSessionId: sessionId, cancellationToken);

        session.SessionDate = request.SessionDate;
        session.StartDatetime = start;
        session.EndDatetime = end;
        session.Status = request.Status;
        session.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadDtoAsync(session.SessionId, cancellationToken);
    }

    public async Task<LectureSessionDto> UpdateStatusAsync(
        long sessionId,
        LectureSessionStatus status,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status))
            throw new BadRequestException("Invalid lecture session status.");

        var session = await dbContext.LectureSessions
            .Include(s => s.Offering)
            .FirstOrDefaultAsync(s => s.SessionId == sessionId, cancellationToken)
            ?? throw new NotFoundException($"Lecture session with ID {sessionId} was not found.");

        if (currentUserRole == UserRole.Professor && session.Offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        session.Status = status;
        session.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(session.SessionId, cancellationToken);
    }

    public async Task<GenerateLectureSessionsResultDto> GenerateFromScheduleAsync(
        GenerateLectureSessionsRequestDto request,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        if (request.ToDate < request.FromDate)
            throw new BadRequestException("ToDate must not precede FromDate.");

        if (request.ToDate.DayNumber - request.FromDate.DayNumber > 366)
            throw new BadRequestException("Cannot generate sessions across more than 366 days in one request.");

        var schedule = await dbContext.LectureSchedules
            .Include(s => s.Offering).ThenInclude(o => o.Course)
            .FirstOrDefaultAsync(s => s.ScheduleId == request.ScheduleId, cancellationToken)
            ?? throw new NotFoundException($"Lecture schedule with ID {request.ScheduleId} was not found.");

        if (currentUserRole == UserRole.Professor && schedule.Offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        var effectiveStart = schedule.EffectiveFrom.HasValue && schedule.EffectiveFrom.Value > request.FromDate
            ? schedule.EffectiveFrom.Value
            : request.FromDate;

        var effectiveEnd = schedule.EffectiveUntil.HasValue && schedule.EffectiveUntil.Value < request.ToDate
            ? schedule.EffectiveUntil.Value
            : request.ToDate;

        if (effectiveEnd < effectiveStart)
        {
            return new GenerateLectureSessionsResultDto(0, 0, []);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var rangeStartDt = effectiveStart.ToDateTime(TimeOnly.MinValue);
        var rangeEndDt = effectiveEnd.ToDateTime(TimeOnly.MaxValue);

        var existingSessions = await dbContext.LectureSessions
            .AsNoTracking()
            .Where(s =>
                s.OfferingId == schedule.OfferingId &&
                s.StartDatetime <= rangeEndDt &&
                s.EndDatetime >= rangeStartDt)
            .ToListAsync(cancellationToken);

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var created = new List<LectureSession>();
        var skipped = 0;

        for (var date = effectiveStart; date <= effectiveEnd; date = date.AddDays(1))
        {
            if (AcademicHelpers.ToDayOfWeekValue(date.DayOfWeek) != schedule.DayOfWeek)
                continue;

            var startDt = AcademicHelpers.ToUnspecified(date.ToDateTime(schedule.StartTime));
            var endDt = AcademicHelpers.ToUnspecified(date.ToDateTime(schedule.EndTime));

            var exactStartExists = existingSessions.Any(e => e.StartDatetime == startDt);
            var overlapsActive = existingSessions.Any(e =>
                e.Status != LectureSessionStatus.Cancelled &&
                startDt < e.EndDatetime &&
                endDt > e.StartDatetime);

            if (exactStartExists || overlapsActive)
            {
                skipped++;
                continue;
            }

            var session = new LectureSession
            {
                ScheduleId = schedule.ScheduleId,
                OfferingId = schedule.OfferingId,
                SessionDate = date,
                StartDatetime = startDt,
                EndDatetime = endDt,
                Status = LectureSessionStatus.Scheduled,
                CreatedAt = now,
                UpdatedAt = now
            };
            created.Add(session);
            existingSessions.Add(session);
        }

        if (created.Count > 0)
        {
            dbContext.LectureSessions.AddRange(created);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        var dtos = created
            .Select(s => new LectureSessionDto(
                s.SessionId,
                s.ScheduleId,
                s.OfferingId,
                schedule.Offering.Course.CourseCode,
                schedule.Offering.Course.CourseName,
                schedule.Offering.Group,
                s.SessionDate,
                s.StartDatetime,
                s.EndDatetime,
                s.Status,
                s.CreatedAt,
                s.UpdatedAt))
            .ToList();

        return new GenerateLectureSessionsResultDto(dtos.Count, skipped, dtos);
    }

    private async Task EnsureNoDuplicateOrOverlapAsync(
        long offeringId,
        DateTime start,
        DateTime end,
        long? excludeSessionId,
        CancellationToken cancellationToken)
    {
        var exactDuplicate = await dbContext.LectureSessions.AnyAsync(s =>
            s.OfferingId == offeringId &&
            s.StartDatetime == start &&
            (!excludeSessionId.HasValue || s.SessionId != excludeSessionId.Value), cancellationToken);

        if (exactDuplicate)
            throw new ConflictException("A lecture session already exists for this course group at the exact start datetime.");

        var overlapping = await dbContext.LectureSessions.AnyAsync(s =>
            s.OfferingId == offeringId &&
            s.Status != LectureSessionStatus.Cancelled &&
            (!excludeSessionId.HasValue || s.SessionId != excludeSessionId.Value) &&
            start < s.EndDatetime &&
            end > s.StartDatetime, cancellationToken);

        if (overlapping)
            throw new ConflictException("This lecture session overlaps with an existing non-cancelled session in the same course group.");
    }

    private async Task<LectureSessionDto> LoadDtoAsync(long sessionId, CancellationToken cancellationToken)
    {
        var loaded = await dbContext.LectureSessions.AsNoTracking()
            .Include(s => s.Offering).ThenInclude(o => o.Course)
            .FirstAsync(s => s.SessionId == sessionId, cancellationToken);

        return AcademicHelpers.ToDto(loaded);
    }
}
