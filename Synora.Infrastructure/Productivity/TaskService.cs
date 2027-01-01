using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Productivity;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;
using DomainTaskStatus = Synora.Domain.Enums.TaskStatus;

namespace Synora.Infrastructure.Productivity;

public sealed class TaskService(
    AppDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : ITaskService
{
    public async Task<TaskItemDto> CreateAsync(
        long studentId,
        CreateTaskRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Priority))
            throw new BadRequestException("Invalid task priority.");

        var title = request.Title.Trim();
        if (string.IsNullOrWhiteSpace(title))
            throw new BadRequestException("Task title is required.");

        var startDate = request.StartDate.HasValue
            ? ProductivityHelpers.ToUnspecified(request.StartDate.Value)
            : (DateTime?)null;
        var dueDate = request.DueDate.HasValue
            ? ProductivityHelpers.ToUnspecified(request.DueDate.Value)
            : (DateTime?)null;

        ProductivityHelpers.ValidateTaskDates(startDate, dueDate);

        if (request.EstimatedDuration is <= 0)
            throw new BadRequestException("Estimated duration must be greater than zero.");

        if (request.ParentTaskId.HasValue)
        {
            await EnsureValidParentAsync(request.ParentTaskId.Value, studentId, currentTaskId: null, cancellationToken);
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var task = new TaskItem
        {
            StudentId = studentId,
            ParentTaskId = request.ParentTaskId,
            Title = title,
            Description = request.Description?.Trim(),
            SourceType = TaskSourceType.Manual,
            Priority = request.Priority,
            Status = DomainTaskStatus.Pending,
            StartDate = startDate,
            DueDate = dueDate,
            EstimatedDuration = request.EstimatedDuration,
            CreatedAt = now,
            CompletedAt = null,
            UpdatedAt = now
        };

        dbContext.Tasks.Add(task);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ProductivityHelpers.ToDto(task, subTaskCount: 0);
    }

    public async Task<PagedResultDto<TaskItemDto>> GetMyTasksAsync(
        long studentId,
        TaskQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var q = dbContext.Tasks
            .AsNoTracking()
            .Where(t => t.StudentId == studentId);

        if (query.Status.HasValue)
            q = q.Where(t => t.Status == query.Status.Value);

        if (query.Priority.HasValue)
            q = q.Where(t => t.Priority == query.Priority.Value);

        if (query.SourceType.HasValue)
            q = q.Where(t => t.SourceType == query.SourceType.Value);

        if (query.ParentTaskId.HasValue)
            q = q.Where(t => t.ParentTaskId == query.ParentTaskId.Value);
        else if (query.TopLevelOnly)
            q = q.Where(t => t.ParentTaskId == null);

        if (query.DueFrom.HasValue)
        {
            var from = ProductivityHelpers.ToUnspecified(query.DueFrom.Value);
            q = q.Where(t => t.DueDate != null && t.DueDate >= from);
        }

        if (query.DueTo.HasValue)
        {
            var to = ProductivityHelpers.ToUnspecified(query.DueTo.Value);
            q = q.Where(t => t.DueDate != null && t.DueDate <= to);
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        if (query.Upcoming && query.Overdue)
        {
            throw new BadRequestException("Cannot combine 'upcoming' and 'overdue' filters.");
        }

        if (query.Upcoming)
        {
            q = q.Where(t =>
                t.DueDate != null &&
                t.DueDate >= now &&
                (t.Status == DomainTaskStatus.Pending || t.Status == DomainTaskStatus.InProgress));
        }
        else if (query.Overdue)
        {
            q = q.Where(t =>
                t.DueDate != null &&
                t.DueDate < now &&
                (t.Status == DomainTaskStatus.Pending || t.Status == DomainTaskStatus.InProgress));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            q = q.Where(t =>
                t.Title.ToLower().Contains(term) ||
                (t.Description != null && t.Description.ToLower().Contains(term)));
        }

        var total = await q.CountAsync(cancellationToken);

        var descending = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        q = (query.SortBy?.Trim().ToLowerInvariant()) switch
        {
            "priority" => descending
                ? q.OrderByDescending(t => t.Priority).ThenBy(t => t.TaskId)
                : q.OrderBy(t => t.Priority).ThenBy(t => t.TaskId),
            "createdat" => descending
                ? q.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.TaskId)
                : q.OrderBy(t => t.CreatedAt).ThenBy(t => t.TaskId),
            "updatedat" => descending
                ? q.OrderByDescending(t => t.UpdatedAt).ThenByDescending(t => t.TaskId)
                : q.OrderBy(t => t.UpdatedAt).ThenBy(t => t.TaskId),
            "title" => descending
                ? q.OrderByDescending(t => t.Title).ThenBy(t => t.TaskId)
                : q.OrderBy(t => t.Title).ThenBy(t => t.TaskId),
            "status" => descending
                ? q.OrderByDescending(t => t.Status).ThenBy(t => t.TaskId)
                : q.OrderBy(t => t.Status).ThenBy(t => t.TaskId),
            _ => descending
                ? q.OrderByDescending(t => t.DueDate.HasValue).ThenByDescending(t => t.DueDate).ThenByDescending(t => t.TaskId)
                : q.OrderByDescending(t => t.DueDate.HasValue).ThenBy(t => t.DueDate).ThenBy(t => t.TaskId)
        };

        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TaskItemDto(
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
                t.SubTasks.Count))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<TaskItemDto>(items, query.Page, query.PageSize, total);
    }

    public async Task<TaskItemDto> GetByIdAsync(
        long taskId,
        long currentUserId,
        CancellationToken cancellationToken = default)
    {
        var task = await dbContext.Tasks
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TaskId == taskId, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {taskId} was not found.");

        if (task.StudentId != currentUserId)
            throw new ForbiddenException("You can only access your own tasks.");

        var subTaskCount = await dbContext.Tasks.CountAsync(t => t.ParentTaskId == taskId, cancellationToken);
        return ProductivityHelpers.ToDto(task, subTaskCount);
    }

    public async Task<TaskItemDto> UpdateAsync(
        long taskId,
        long currentUserId,
        UpdateTaskRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Priority))
            throw new BadRequestException("Invalid task priority.");

        if (!Enum.IsDefined(request.Status))
            throw new BadRequestException("Invalid task status.");

        var title = request.Title.Trim();
        if (string.IsNullOrWhiteSpace(title))
            throw new BadRequestException("Task title is required.");

        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.TaskId == taskId, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {taskId} was not found.");

        if (task.StudentId != currentUserId)
            throw new ForbiddenException("You can only modify your own tasks.");

        var startDate = request.StartDate.HasValue
            ? ProductivityHelpers.ToUnspecified(request.StartDate.Value)
            : (DateTime?)null;
        var dueDate = request.DueDate.HasValue
            ? ProductivityHelpers.ToUnspecified(request.DueDate.Value)
            : (DateTime?)null;

        ProductivityHelpers.ValidateTaskDates(startDate, dueDate);

        if (request.EstimatedDuration is <= 0)
            throw new BadRequestException("Estimated duration must be greater than zero.");

        if (request.ParentTaskId.HasValue)
        {
            await EnsureValidParentAsync(request.ParentTaskId.Value, currentUserId, taskId, cancellationToken);
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        task.ParentTaskId = request.ParentTaskId;
        task.Title = title;
        task.Description = request.Description?.Trim();
        task.Priority = request.Priority;
        ProductivityHelpers.ApplyTaskStatus(task, request.Status, now);
        task.StartDate = startDate;
        task.DueDate = dueDate;
        task.EstimatedDuration = request.EstimatedDuration;
        task.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        var subTaskCount = await dbContext.Tasks.CountAsync(t => t.ParentTaskId == taskId, cancellationToken);
        return ProductivityHelpers.ToDto(task, subTaskCount);
    }

    public async Task<TaskItemDto> UpdateStatusAsync(
        long taskId,
        long currentUserId,
        DomainTaskStatus status,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status))
            throw new BadRequestException("Invalid task status.");

        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.TaskId == taskId, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {taskId} was not found.");

        if (task.StudentId != currentUserId)
            throw new ForbiddenException("You can only modify your own tasks.");

        var now = dateTimeProvider.UnspecifiedUtcNow;
        ProductivityHelpers.ApplyTaskStatus(task, status, now);
        task.UpdatedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);

        var subTaskCount = await dbContext.Tasks.CountAsync(t => t.ParentTaskId == taskId, cancellationToken);
        return ProductivityHelpers.ToDto(task, subTaskCount);
    }

    public async Task<TaskItemDto> UpdatePriorityAsync(
        long taskId,
        long currentUserId,
        TaskPriority priority,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(priority))
            throw new BadRequestException("Invalid task priority.");

        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.TaskId == taskId, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {taskId} was not found.");

        if (task.StudentId != currentUserId)
            throw new ForbiddenException("You can only modify your own tasks.");

        task.Priority = priority;
        task.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        var subTaskCount = await dbContext.Tasks.CountAsync(t => t.ParentTaskId == taskId, cancellationToken);
        return ProductivityHelpers.ToDto(task, subTaskCount);
    }

    public Task<TaskItemDto> CancelAsync(
        long taskId,
        long currentUserId,
        CancellationToken cancellationToken = default)
    {
        return UpdateStatusAsync(taskId, currentUserId, DomainTaskStatus.Cancelled, cancellationToken);
    }

    public async Task DeleteAsync(
        long taskId,
        long currentUserId,
        CancellationToken cancellationToken = default)
    {
        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.TaskId == taskId, cancellationToken)
            ?? throw new NotFoundException($"Task with ID {taskId} was not found.");

        if (task.StudentId != currentUserId)
            throw new ForbiddenException("You can only delete your own tasks.");

        var hasSubTasks = await dbContext.Tasks.AnyAsync(t => t.ParentTaskId == taskId, cancellationToken);
        if (hasSubTasks)
        {
            throw new ConflictException(
                "Cannot delete a task that has subtasks. Remove or reassign subtasks first, or cancel the task instead.");
        }

        var hasReminders = await dbContext.Reminders.AnyAsync(r => r.TaskId == taskId, cancellationToken);
        if (hasReminders)
        {
            throw new ConflictException(
                "Cannot delete a task that has linked reminders. Cancel or unlink reminders first, or cancel the task instead.");
        }

        dbContext.Tasks.Remove(task);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureValidParentAsync(
        long parentTaskId,
        long studentId,
        long? currentTaskId,
        CancellationToken cancellationToken)
    {
        if (currentTaskId.HasValue && parentTaskId == currentTaskId.Value)
            throw new BadRequestException("A task cannot be its own parent.");

        var parent = await dbContext.Tasks
            .AsNoTracking()
            .Select(t => new { t.TaskId, t.StudentId, t.ParentTaskId })
            .FirstOrDefaultAsync(t => t.TaskId == parentTaskId, cancellationToken)
            ?? throw new NotFoundException($"Parent task with ID {parentTaskId} was not found.");

        if (parent.StudentId != studentId)
            throw new ForbiddenException("Parent task must belong to you.");

        if (!currentTaskId.HasValue)
            return;

        // Walk ancestors to prevent circular task hierarchies.
        var visited = new HashSet<long> { currentTaskId.Value, parent.TaskId };
        var nextParentId = parent.ParentTaskId;

        while (nextParentId.HasValue)
        {
            if (nextParentId.Value == currentTaskId.Value)
                throw new BadRequestException("Setting this parent task would create a circular hierarchy.");

            if (!visited.Add(nextParentId.Value))
                break;

            nextParentId = await dbContext.Tasks
                .AsNoTracking()
                .Where(t => t.TaskId == nextParentId.Value)
                .Select(t => t.ParentTaskId)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
