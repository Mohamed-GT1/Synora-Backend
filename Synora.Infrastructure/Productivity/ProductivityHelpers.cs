using Synora.Application.DTOs.Productivity;
using Synora.Domain.Entities;
using Synora.Domain.Exceptions;
using DomainTaskStatus = Synora.Domain.Enums.TaskStatus;

namespace Synora.Infrastructure.Productivity;

internal static class ProductivityHelpers
{
    public static DateTime ToUnspecified(DateTime dt)
    {
        var utc = dt.Kind == DateTimeKind.Local ? dt.ToUniversalTime() : dt;
        return DateTime.SpecifyKind(utc, DateTimeKind.Unspecified);
    }

    public static void ValidateTaskDates(DateTime? startDate, DateTime? dueDate)
    {
        if (startDate.HasValue && dueDate.HasValue && dueDate.Value < startDate.Value)
        {
            throw new BadRequestException("Due date must not precede start date.");
        }
    }

    public static void ApplyTaskStatus(TaskItem task, DomainTaskStatus targetStatus, DateTime now)
    {
        var wasCompleted = task.Status == DomainTaskStatus.Completed;
        task.Status = targetStatus;

        if (targetStatus == DomainTaskStatus.Completed)
        {
            if (!wasCompleted || task.CompletedAt is null)
            {
                task.CompletedAt = now;
            }
        }
        else
        {
            task.CompletedAt = null;
        }
    }

    public static (string Title, string Message) BuildReminderNotificationContent(
        Reminder reminder,
        string? taskTitle,
        string? courseCode,
        DateTime? sessionStartDatetime)
    {
        if (!string.IsNullOrWhiteSpace(reminder.Title))
        {
            var title = reminder.Title.Trim();
            var message = !string.IsNullOrWhiteSpace(reminder.Description)
                ? reminder.Description.Trim()
                : taskTitle is not null
                    ? $"Reminder for task: {taskTitle}."
                    : courseCode is not null && sessionStartDatetime.HasValue
                        ? $"Reminder for {courseCode} lecture session at {sessionStartDatetime:yyyy-MM-dd HH:mm} UTC."
                        : $"Reminder scheduled for {reminder.ReminderDatetime:yyyy-MM-dd HH:mm} UTC is now due.";
            return (title, message);
        }

        if (taskTitle is not null)
        {
            var message = !string.IsNullOrWhiteSpace(reminder.Description)
                ? reminder.Description.Trim()
                : $"Reminder for task: {taskTitle}.";
            return ($"Task Reminder: {taskTitle}", message);
        }

        if (courseCode is not null)
        {
            var message = !string.IsNullOrWhiteSpace(reminder.Description)
                ? reminder.Description.Trim()
                : sessionStartDatetime.HasValue
                    ? $"Your {courseCode} lecture session starts at {sessionStartDatetime:yyyy-MM-dd HH:mm} UTC."
                    : $"Reminder for your {courseCode} lecture session.";
            return ($"Lecture Reminder: {courseCode}", message);
        }

        return (
            "Reminder",
            !string.IsNullOrWhiteSpace(reminder.Description)
                ? reminder.Description.Trim()
                : $"Reminder scheduled for {reminder.ReminderDatetime:yyyy-MM-dd HH:mm} UTC is now due.");
    }

    public static TaskItemDto ToDto(TaskItem t, int subTaskCount) => new(
        t.TaskId,
        t.StudentId,
        t.ParentTaskId,
        t.Title,
        t.Description,
        t.SourceType,
        t.Priority,
        t.Status,
        t.StartDate,
        t.DueDate,
        t.EstimatedDuration,
        t.CreatedAt,
        t.CompletedAt,
        t.UpdatedAt,
        subTaskCount);

    public static ReminderDto ToDto(Reminder r) => new(
        r.ReminderId,
        r.StudentId,
        r.TaskId,
        r.Task?.Title,
        r.SessionId,
        r.Session?.SessionDate,
        r.Session?.StartDatetime,
        r.Session?.Offering?.Course?.CourseCode,
        r.ReminderDatetime,
        r.ReminderStatus,
        r.Title,
        r.Description,
        r.CreatedAt,
        r.UpdatedAt);

    public static NotificationDto ToDto(Notification n) => new(
        n.NotificationId,
        n.UserId,
        n.ReminderId,
        n.Type,
        n.Title,
        n.Message,
        n.IsRead,
        n.SentAt,
        n.CreatedAt);
}
