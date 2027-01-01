using System.Reflection;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using DomainTaskStatus = Synora.Domain.Enums.TaskStatus;

namespace Synora.Tests.UnitTests;

public class ProductivityRulesTests
{
    private static readonly Type HelperType = typeof(Synora.Infrastructure.DependencyInjection).Assembly
        .GetType("Synora.Infrastructure.Productivity.ProductivityHelpers", throwOnError: true)!;

    private static DateTime ToUnspecified(DateTime dt)
    {
        var method = HelperType.GetMethod("ToUnspecified", BindingFlags.Public | BindingFlags.Static)!;
        return (DateTime)method.Invoke(null, [dt])!;
    }

    private static void ValidateTaskDates(DateTime? start, DateTime? due)
    {
        var method = HelperType.GetMethod("ValidateTaskDates", BindingFlags.Public | BindingFlags.Static)!;
        try
        {
            method.Invoke(null, [start, due]);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            throw ex.InnerException;
        }
    }

    private static void ApplyTaskStatus(TaskItem task, DomainTaskStatus status, DateTime now)
    {
        var method = HelperType.GetMethod("ApplyTaskStatus", BindingFlags.Public | BindingFlags.Static)!;
        method.Invoke(null, [task, status, now]);
    }

    private static (string Title, string Message) BuildNotification(
        Reminder reminder, string? taskTitle, string? courseCode, DateTime? sessionStart)
    {
        var method = HelperType.GetMethod("BuildReminderNotificationContent", BindingFlags.Public | BindingFlags.Static)!;
        return ((string Title, string Message))method.Invoke(null, [reminder, taskTitle, courseCode, sessionStart])!;
    }

    [Fact]
    public void ToUnspecified_NormalizesUtcAndLocalToUnspecified()
    {
        var utc = new DateTime(2027, 2, 10, 12, 30, 0, DateTimeKind.Utc);
        var normalizedUtc = ToUnspecified(utc);
        Assert.Equal(DateTimeKind.Unspecified, normalizedUtc.Kind);
        Assert.Equal(utc.Ticks, normalizedUtc.Ticks);

        var local = new DateTime(2027, 2, 10, 12, 30, 0, DateTimeKind.Local);
        var normalizedLocal = ToUnspecified(local);
        Assert.Equal(DateTimeKind.Unspecified, normalizedLocal.Kind);
        Assert.Equal(local.ToUniversalTime().Ticks, normalizedLocal.Ticks);
    }

    [Fact]
    public void ValidateTaskDates_RejectsDueBeforeStart_AllowsEqualAndNull()
    {
        var start = new DateTime(2027, 2, 10, 10, 0, 0);
        ValidateTaskDates(start, start);
        ValidateTaskDates(start, start.AddDays(1));
        ValidateTaskDates(null, start);
        ValidateTaskDates(start, null);
        ValidateTaskDates(null, null);

        Assert.Throws<BadRequestException>(() => ValidateTaskDates(start, start.AddMinutes(-1)));
    }

    [Fact]
    public void ApplyTaskStatus_ManagesCompletedAtConsistently()
    {
        var t1 = new DateTime(2027, 2, 1, 9, 0, 0);
        var t2 = new DateTime(2027, 2, 2, 11, 0, 0);
        var task = new TaskItem { Status = DomainTaskStatus.Pending, CompletedAt = null };

        ApplyTaskStatus(task, DomainTaskStatus.InProgress, t1);
        Assert.Equal(DomainTaskStatus.InProgress, task.Status);
        Assert.Null(task.CompletedAt);

        ApplyTaskStatus(task, DomainTaskStatus.Completed, t1);
        Assert.Equal(DomainTaskStatus.Completed, task.Status);
        Assert.Equal(t1, task.CompletedAt);

        // Re-saving as Completed preserves original completion timestamp.
        ApplyTaskStatus(task, DomainTaskStatus.Completed, t2);
        Assert.Equal(t1, task.CompletedAt);

        // Moving away from Completed clears CompletedAt.
        ApplyTaskStatus(task, DomainTaskStatus.Cancelled, t2);
        Assert.Equal(DomainTaskStatus.Cancelled, task.Status);
        Assert.Null(task.CompletedAt);
    }

    [Fact]
    public void BuildReminderNotificationContent_HandlesTaskLectureAndStandalone()
    {
        var dt = new DateTime(2027, 3, 1, 8, 30, 0);

        // Task reminder without custom title
        var taskReminder = new Reminder { TaskId = 1, ReminderDatetime = dt };
        var (tTitle, tMsg) = BuildNotification(taskReminder, "Study SQL", null, null);
        Assert.Equal("Task Reminder: Study SQL", tTitle);
        Assert.Contains("Study SQL", tMsg);

        // Lecture session reminder without custom title
        var sessionReminder = new Reminder { SessionId = 2, ReminderDatetime = dt };
        var (sTitle, sMsg) = BuildNotification(sessionReminder, null, "CS202", dt);
        Assert.Equal("Lecture Reminder: CS202", sTitle);
        Assert.Contains("CS202", sMsg);

        // Standalone reminder with no title/description
        var standalone = new Reminder { ReminderDatetime = dt };
        var (stTitle, stMsg) = BuildNotification(standalone, null, null, null);
        Assert.Equal("Reminder", stTitle);
        Assert.Contains("2027-03-01 08:30", stMsg);

        // Explicit title and description take precedence
        var custom = new Reminder { Title = "Buy notebook", Description = "Before lab", ReminderDatetime = dt };
        var (cTitle, cMsg) = BuildNotification(custom, null, null, null);
        Assert.Equal("Buy notebook", cTitle);
        Assert.Equal("Before lab", cMsg);
    }
}
