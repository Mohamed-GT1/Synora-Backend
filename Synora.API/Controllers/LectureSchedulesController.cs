using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Academic;
using Synora.Application.Interfaces;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/lecture-schedules")]
[Authorize]
public sealed class LectureSchedulesController(
    ILectureScheduleService lectureScheduleService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LectureScheduleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LectureScheduleDto>>> GetAll(
        [FromQuery] long? offeringId,
        [FromQuery] DayOfWeekValue? dayOfWeek,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await lectureScheduleService.GetAsync(offeringId, dayOfWeek, userId, role, cancellationToken));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(LectureScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LectureScheduleDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await lectureScheduleService.GetByIdAsync(id, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType(typeof(LectureScheduleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LectureScheduleDto>> Create(
        [FromBody] CreateLectureScheduleRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await lectureScheduleService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.ScheduleId }, created);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(LectureScheduleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LectureScheduleDto>> Update(
        long id,
        [FromBody] UpdateLectureScheduleRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await lectureScheduleService.UpdateAsync(id, request, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        await lectureScheduleService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    private (long UserId, UserRole Role) RequireCurrentUser()
    {
        var userId = currentUserService.UserId
            ?? throw new UnauthorizedAppException("Authenticated user identity is missing.");
        var role = currentUserService.Role
            ?? throw new UnauthorizedAppException("Authenticated user role is missing.");
        return (userId, role);
    }
}
