using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Productivity;
using Synora.Application.Interfaces;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize(Roles = "Student")]
public sealed class TasksController(
    ITaskService taskService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(TaskItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemDto>> Create(
        [FromBody] CreateTaskRequestDto request,
        CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        var created = await taskService.CreateAsync(studentId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.TaskId }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<TaskItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResultDto<TaskItemDto>>> GetMyTasks(
        [FromQuery] TaskQueryParameters query,
        CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await taskService.GetMyTasksAsync(studentId, query, cancellationToken));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(TaskItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await taskService.GetByIdAsync(id, studentId, cancellationToken));
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(TaskItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemDto>> Update(
        long id,
        [FromBody] UpdateTaskRequestDto request,
        CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await taskService.UpdateAsync(id, studentId, request, cancellationToken));
    }

    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(TaskItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemDto>> UpdateStatus(
        long id,
        [FromBody] UpdateTaskStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await taskService.UpdateStatusAsync(id, studentId, request.Status, cancellationToken));
    }

    [HttpPatch("{id:long}/priority")]
    [ProducesResponseType(typeof(TaskItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemDto>> UpdatePriority(
        long id,
        [FromBody] UpdateTaskPriorityRequestDto request,
        CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await taskService.UpdatePriorityAsync(id, studentId, request.Priority, cancellationToken));
    }

    [HttpPost("{id:long}/cancel")]
    [ProducesResponseType(typeof(TaskItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskItemDto>> Cancel(long id, CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await taskService.CancelAsync(id, studentId, cancellationToken));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        await taskService.DeleteAsync(id, studentId, cancellationToken);
        return NoContent();
    }

    private long RequireCurrentUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAppException("Authenticated user identity is missing.");
}
