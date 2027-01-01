using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Productivity;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Productivity;

public sealed class ReminderService(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IReminderService
{
    public async Task<ReminderDto> CreateAsync(
        long studentId,
        CreateReminderRequestDto request,
        CancellationToken cancellationToken = default)
    {
        await ValidateAssociationAsync(studentId, request.TaskId, request.SessionId, cancellationToken);

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var reminder = new Reminder
        {
            StudentId = studentId,
            TaskId = request.TaskId,
            SessionId = request.SessionId,
            ReminderDatetime = ProductivityHelpers.ToUnspecified(request.ReminderDatetime),
            ReminderStatus = ReminderStatus.Scheduled,
            Title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        dbContext.Reminders.Add(reminder);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await LoadDtoAsync(reminder.ReminderId, cancellationToken);
    }

    public async Task<PagedResultDto<ReminderDto>> GetMyRemindersAsync(
        long studentId,
        ReminderQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var q = BaseQuery().Where(r => r.StudentId == studentId);

        if (query.Status.HasValue)
            q = q.Where(r => r.ReminderStatus == query.Status.Value);

        if (query.TaskId.HasValue)
            q = q.Where(r => r.TaskId == query.TaskId.Value);

        if (query.SessionId.HasValue)
            q = q.Where(r => r.SessionId == query.SessionId.Value);

        if (query.StandaloneOnly)
            q = q.Where(r => r.TaskId == null && r.SessionId == null);

        if (query.Upcoming)
        {
            var now = dateTimeProvider.UnspecifiedUtcNow;
            q = q.Where(r =>
                r.ReminderStatus == ReminderStatus.Scheduled &&
                r.ReminderDatetime >= now);
        }

        if (query.FromDatetime.HasValue)
        {
            var from = ProductivityHelpers.ToUnspecified(query.FromDatetime.Value);
            q = q.Where(r => r.ReminderDatetime >= from);
        }

        if (query.ToDatetime.HasValue)
        {
            var to = ProductivityHelpers.ToUnspecified(query.ToDatetime.Value);
            q = q.Where(r => r.ReminderDatetime <= to);
        }

        var total = await q.CountAsync(cancellationToken);
        var items = await q
            .OrderBy(r => r.ReminderDatetime)
            .ThenBy(r => r.ReminderId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResultDto<ReminderDto>(
            items.Select(ProductivityHelpers.ToDto).ToList(),
            query.Page,
            query.PageSize,
            total);
    }

    public async Task<ReminderDto> GetByIdAsync(
        long reminderId,
        long currentUserId,
        CancellationToken cancellationToken = default)
    {
        var reminder = await BaseQuery()
            .FirstOrDefaultAsync(r => r.ReminderId == reminderId, cancellationToken)
            ?? throw new NotFoundException($"Reminder with ID {reminderId} was not found.");

        if (reminder.StudentId != currentUserId)
            throw new ForbiddenException("You can only access your own reminders.");

        return ProductivityHelpers.ToDto(reminder);
    }

    public async Task<ReminderDto> UpdateAsync(
        long reminderId,
        long currentUserId,
        UpdateReminderRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var reminder = await dbContext.Reminders
            .FirstOrDefaultAsync(r => r.ReminderId == reminderId, cancellationToken)
            ?? throw new NotFoundException($"Reminder with ID {reminderId} was not found.");

        if (reminder.StudentId != currentUserId)
            throw new ForbiddenException("You can only modify your own reminders.");

        if (reminder.ReminderStatus != ReminderStatus.Scheduled)
        {
            throw new ConflictException(
                $"Only Scheduled reminders can be updated. Current status: {reminder.ReminderStatus}.");
        }

        await ValidateAssociationAsync(currentUserId, request.TaskId, request.SessionId, cancellationToken);

        reminder.TaskId = request.TaskId;
        reminder.SessionId = request.SessionId;
        reminder.ReminderDatetime = ProductivityHelpers.ToUnspecified(request.ReminderDatetime);
        reminder.Title = string.IsNullOrWhiteSpace(request.Title) ? null : request.Title.Trim();
        reminder.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        reminder.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadDtoAsync(reminder.ReminderId, cancellationToken);
    }

    public async Task<ReminderDto> CancelAsync(
        long reminderId,
        long currentUserId,
        CancellationToken cancellationToken = default)
    {
        var reminder = await dbContext.Reminders
            .FirstOrDefaultAsync(r => r.ReminderId == reminderId, cancellationToken)
            ?? throw new NotFoundException($"Reminder with ID {reminderId} was not found.");

        if (reminder.StudentId != currentUserId)
            throw new ForbiddenException("You can only cancel your own reminders.");

        if (reminder.ReminderStatus != ReminderStatus.Scheduled)
        {
            throw new ConflictException(
                $"Only Scheduled reminders can be cancelled. Current status: {reminder.ReminderStatus}.");
        }

        reminder.ReminderStatus = ReminderStatus.Cancelled;
        reminder.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await LoadDtoAsync(reminder.ReminderId, cancellationToken);
    }

    private async Task ValidateAssociationAsync(
        long studentId,
        long? taskId,
        long? sessionId,
        CancellationToken cancellationToken)
    {
        if (taskId.HasValue && sessionId.HasValue)
        {
            throw new BadRequestException(
                "A reminder can be linked to either a task or a lecture session, or neither (standalone), but not both.");
        }

        if (taskId.HasValue)
        {
            var task = await dbContext.Tasks
                .AsNoTracking()
                .Select(t => new { t.TaskId, t.StudentId })
                .FirstOrDefaultAsync(t => t.TaskId == taskId.Value, cancellationToken)
                ?? throw new NotFoundException($"Task with ID {taskId.Value} was not found.");

            if (task.StudentId != studentId)
                throw new ForbiddenException("You can only create reminders for your own tasks.");
        }

        if (sessionId.HasValue)
        {
            var session = await dbContext.LectureSessions
                .AsNoTracking()
                .Select(s => new { s.SessionId, s.OfferingId })
                .FirstOrDefaultAsync(s => s.SessionId == sessionId.Value, cancellationToken)
                ?? throw new NotFoundException($"Lecture session with ID {sessionId.Value} was not found.");

            var isEnrolled = await dbContext.Enrollments.AnyAsync(e =>
                e.OfferingId == session.OfferingId &&
                e.StudentId == studentId &&
                e.EnrollmentStatus == EnrollmentStatus.Approved, cancellationToken);

            if (!isEnrolled)
                throw new ForbiddenException("You can only create reminders for lecture sessions of courses you are enrolled in.");
        }
    }

    private IQueryable<Reminder> BaseQuery() =>
        dbContext.Reminders
            .AsNoTracking()
            .Include(r => r.Task)
            .Include(r => r.Session).ThenInclude(s => s!.Offering).ThenInclude(o => o.Course);

    private async Task<ReminderDto> LoadDtoAsync(long reminderId, CancellationToken cancellationToken)
    {
        var loaded = await BaseQuery()
            .FirstAsync(r => r.ReminderId == reminderId, cancellationToken);
        return ProductivityHelpers.ToDto(loaded);
    }
}
