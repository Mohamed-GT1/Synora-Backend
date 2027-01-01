using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Productivity;
using Synora.Application.Interfaces;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/reminders")]
[Authorize(Roles = "Student")]
public sealed class RemindersController(
    IReminderService reminderService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ReminderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReminderDto>> Create(
        [FromBody] CreateReminderRequestDto request,
        CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        var created = await reminderService.CreateAsync(studentId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.ReminderId }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<ReminderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<ReminderDto>>> GetMyReminders(
        [FromQuery] ReminderQueryParameters query,
        CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await reminderService.GetMyRemindersAsync(studentId, query, cancellationToken));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ReminderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReminderDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await reminderService.GetByIdAsync(id, studentId, cancellationToken));
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(ReminderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReminderDto>> Update(
        long id,
        [FromBody] UpdateReminderRequestDto request,
        CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await reminderService.UpdateAsync(id, studentId, request, cancellationToken));
    }

    [HttpPost("{id:long}/cancel")]
    [ProducesResponseType(typeof(ReminderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReminderDto>> Cancel(long id, CancellationToken cancellationToken)
    {
        var studentId = RequireCurrentUserId();
        return Ok(await reminderService.CancelAsync(id, studentId, cancellationToken));
    }

    private long RequireCurrentUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAppException("Authenticated user identity is missing.");
}
