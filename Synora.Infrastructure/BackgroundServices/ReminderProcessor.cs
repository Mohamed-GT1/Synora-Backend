using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Infrastructure.Persistence;
using Synora.Infrastructure.Productivity;

namespace Synora.Infrastructure.BackgroundServices;

/// <summary>
/// Multi-instance-safe processor for due scheduled reminders using PostgreSQL FOR UPDATE SKIP LOCKED.
/// </summary>
public sealed class ReminderProcessor(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    IOptions<ReminderWorkerOptions> options)
{
    private const string LockDueRemindersSql = """
        SELECT r.reminder_id,
               r.student_id,
               r.task_id,
               r.session_id,
               r.reminder_datetime,
               r.reminder_status,
               r.title,
               r.description,
               r.created_at,
               r.updated_at
        FROM public.reminder r
        WHERE r.reminder_status = 1
          AND r.reminder_datetime <= @now
        ORDER BY r.reminder_datetime, r.reminder_id
        LIMIT @batchSize
        FOR UPDATE SKIP LOCKED
        """;

    public async Task<int> ProcessDueRemindersAsync(CancellationToken cancellationToken = default)
    {
        var batchSize = Math.Clamp(options.Value.BatchSize, 1, 500);
        var now = dateTimeProvider.UnspecifiedUtcNow;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var nowParam = new NpgsqlParameter("@now", NpgsqlDbType.Timestamp) { Value = now };
        var batchParam = new NpgsqlParameter("@batchSize", NpgsqlDbType.Integer) { Value = batchSize };

        var dueReminders = await dbContext.Reminders
            .FromSqlRaw(LockDueRemindersSql, nowParam, batchParam)
            .ToListAsync(cancellationToken);

        if (dueReminders.Count == 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return 0;
        }

        var taskIds = dueReminders
            .Where(r => r.TaskId.HasValue)
            .Select(r => r.TaskId!.Value)
            .Distinct()
            .ToList();

        var sessionIds = dueReminders
            .Where(r => r.SessionId.HasValue)
            .Select(r => r.SessionId!.Value)
            .Distinct()
            .ToList();

        var taskTitles = taskIds.Count == 0
            ? new Dictionary<long, string>()
            : await dbContext.Tasks
                .AsNoTracking()
                .Where(t => taskIds.Contains(t.TaskId))
                .ToDictionaryAsync(t => t.TaskId, t => t.Title, cancellationToken);

        var sessionInfo = sessionIds.Count == 0
            ? new Dictionary<long, (string CourseCode, DateTime StartDatetime)>()
            : await dbContext.LectureSessions
                .AsNoTracking()
                .Where(s => sessionIds.Contains(s.SessionId))
                .Select(s => new
                {
                    s.SessionId,
                    CourseCode = s.Offering.Course.CourseCode,
                    s.StartDatetime
                })
                .ToDictionaryAsync(
                    s => s.SessionId,
                    s => (s.CourseCode, s.StartDatetime),
                    cancellationToken);

        var processed = 0;
        foreach (var reminder in dueReminders)
        {
            // Safety belt: never deliver cancelled or already-sent reminders.
            if (reminder.ReminderStatus != ReminderStatus.Scheduled)
                continue;

            string? taskTitle = reminder.TaskId.HasValue && taskTitles.TryGetValue(reminder.TaskId.Value, out var tTitle)
                ? tTitle
                : null;

            string? courseCode = null;
            DateTime? sessionStart = null;
            if (reminder.SessionId.HasValue && sessionInfo.TryGetValue(reminder.SessionId.Value, out var sInfo))
            {
                courseCode = sInfo.CourseCode;
                sessionStart = sInfo.StartDatetime;
            }

            var (title, message) = ProductivityHelpers.BuildReminderNotificationContent(
                reminder, taskTitle, courseCode, sessionStart);

            dbContext.Notifications.Add(new Notification
            {
                UserId = reminder.StudentId,
                ReminderId = reminder.ReminderId,
                Type = NotificationType.Reminder,
                Title = title,
                Message = message,
                IsRead = false,
                SentAt = now,
                CreatedAt = now
            });

            reminder.ReminderStatus = ReminderStatus.Sent;
            reminder.UpdatedAt = now;
            processed++;
        }

        if (processed > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return processed;
    }
}
