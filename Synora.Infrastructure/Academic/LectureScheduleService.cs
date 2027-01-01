using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Academic;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Academic;

public sealed class LectureScheduleService(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : ILectureScheduleService
{
    public async Task<IReadOnlyList<LectureScheduleDto>> GetAsync(
        long? offeringId,
        DayOfWeekValue? dayOfWeek,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.LectureSchedules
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

        if (offeringId.HasValue)
            q = q.Where(s => s.OfferingId == offeringId.Value);

        if (dayOfWeek.HasValue)
            q = q.Where(s => s.DayOfWeek == dayOfWeek.Value);

        var items = await q
            .OrderBy(s => s.DayOfWeek)
            .ThenBy(s => s.StartTime)
            .ToListAsync(cancellationToken);

        return items.Select(AcademicHelpers.ToDto).ToList();
    }

    public async Task<LectureScheduleDto> GetByIdAsync(
        long scheduleId,
        long currentUserId,
        UserRole currentUserRole,
        CancellationToken cancellationToken = default)
    {
        var schedule = await dbContext.LectureSchedules
            .AsNoTracking()
            .Include(s => s.Offering).ThenInclude(o => o.Course)
            .FirstOrDefaultAsync(s => s.ScheduleId == scheduleId, cancellationToken)
            ?? throw new NotFoundException($"Lecture schedule with ID {scheduleId} was not found.");

        if (currentUserRole == UserRole.Professor && schedule.Offering.ProfessorId != currentUserId)
            throw new ForbiddenException("You are not assigned to this course group.");

        if (currentUserRole == UserRole.Student)
        {
            var enrolled = await dbContext.Enrollments.AnyAsync(e =>
                e.OfferingId == schedule.OfferingId &&
                e.StudentId == currentUserId &&
                e.EnrollmentStatus == EnrollmentStatus.Approved, cancellationToken);
            if (!enrolled)
                throw new ForbiddenException("You are not enrolled in this course group.");
        }

        return AcademicHelpers.ToDto(schedule);
    }

    public async Task<LectureScheduleDto> CreateAsync(
        CreateLectureScheduleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateScheduleFields(request.DayOfWeek, request.StartTime, request.EndTime, request.EffectiveFrom, request.EffectiveUntil);

        var offeringExists = await dbContext.CourseOfferings
            .AnyAsync(o => o.OfferingId == request.OfferingId, cancellationToken);
        if (!offeringExists)
            throw new NotFoundException($"Course offering with ID {request.OfferingId} was not found.");

        await EnsureNoOverlapAsync(
            request.OfferingId,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.EffectiveFrom,
            request.EffectiveUntil,
            excludeScheduleId: null,
            cancellationToken);

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var schedule = new LectureSchedule
        {
            OfferingId = request.OfferingId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            Room = request.Room?.Trim(),
            EffectiveFrom = request.EffectiveFrom,
            EffectiveUntil = request.EffectiveUntil,
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.LectureSchedules.Add(schedule);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(schedule.ScheduleId, cancellationToken);
    }

    public async Task<LectureScheduleDto> UpdateAsync(
        long scheduleId,
        UpdateLectureScheduleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateScheduleFields(request.DayOfWeek, request.StartTime, request.EndTime, request.EffectiveFrom, request.EffectiveUntil);

        var schedule = await dbContext.LectureSchedules
            .FirstOrDefaultAsync(s => s.ScheduleId == scheduleId, cancellationToken)
            ?? throw new NotFoundException($"Lecture schedule with ID {scheduleId} was not found.");

        await EnsureNoOverlapAsync(
            schedule.OfferingId,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.EffectiveFrom,
            request.EffectiveUntil,
            excludeScheduleId: scheduleId,
            cancellationToken);

        schedule.DayOfWeek = request.DayOfWeek;
        schedule.StartTime = request.StartTime;
        schedule.EndTime = request.EndTime;
        schedule.Room = request.Room?.Trim();
        schedule.EffectiveFrom = request.EffectiveFrom;
        schedule.EffectiveUntil = request.EffectiveUntil;
        schedule.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadDtoAsync(schedule.ScheduleId, cancellationToken);
    }

    public async Task DeleteAsync(long scheduleId, CancellationToken cancellationToken = default)
    {
        var schedule = await dbContext.LectureSchedules
            .FirstOrDefaultAsync(s => s.ScheduleId == scheduleId, cancellationToken)
            ?? throw new NotFoundException($"Lecture schedule with ID {scheduleId} was not found.");

        var hasSessions = await dbContext.LectureSessions
            .AnyAsync(s => s.ScheduleId == scheduleId, cancellationToken);
        if (hasSessions)
        {
            throw new ConflictException(
                "Cannot delete a lecture schedule that already has linked lecture sessions.");
        }

        dbContext.LectureSchedules.Remove(schedule);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void ValidateScheduleFields(
        DayOfWeekValue dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        DateOnly? effectiveFrom,
        DateOnly? effectiveUntil)
    {
        if (!Enum.IsDefined(dayOfWeek))
            throw new BadRequestException("Invalid day of week value (must be 1–7, Sunday–Saturday).");

        if (endTime <= startTime)
            throw new BadRequestException("End time must be after start time.");

        if (effectiveFrom.HasValue && effectiveUntil.HasValue && effectiveUntil.Value < effectiveFrom.Value)
            throw new BadRequestException("EffectiveUntil must not precede EffectiveFrom.");
    }

    private async Task EnsureNoOverlapAsync(
        long offeringId,
        DayOfWeekValue dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        DateOnly? effectiveFrom,
        DateOnly? effectiveUntil,
        long? excludeScheduleId,
        CancellationToken cancellationToken)
    {
        var sameDaySchedules = await dbContext.LectureSchedules
            .AsNoTracking()
            .Where(s =>
                s.OfferingId == offeringId &&
                s.DayOfWeek == dayOfWeek &&
                (!excludeScheduleId.HasValue || s.ScheduleId != excludeScheduleId.Value))
            .ToListAsync(cancellationToken);

        var overlaps = sameDaySchedules.Any(existing =>
            startTime < existing.EndTime &&
            endTime > existing.StartTime &&
            AcademicHelpers.DateRangesOverlap(effectiveFrom, effectiveUntil, existing.EffectiveFrom, existing.EffectiveUntil));

        if (overlaps)
        {
            throw new ConflictException(
                $"This schedule overlaps with an existing {dayOfWeek} schedule for the same course group.");
        }
    }

    private async Task<LectureScheduleDto> LoadDtoAsync(long scheduleId, CancellationToken cancellationToken)
    {
        var loaded = await dbContext.LectureSchedules.AsNoTracking()
            .Include(s => s.Offering).ThenInclude(o => o.Course)
            .FirstAsync(s => s.ScheduleId == scheduleId, cancellationToken);

        return AcademicHelpers.ToDto(loaded);
    }
}
