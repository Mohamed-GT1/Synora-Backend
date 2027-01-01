using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Attendance;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/attendance-incidents")]
[Authorize]
public sealed class AttendanceIncidentsController(
    IAttendanceIncidentService incidentService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [Authorize(Roles = "Student")]
    [HttpPost]
    [ProducesResponseType(typeof(AttendanceIncidentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AttendanceIncidentDto>> Report(
        [FromBody] CreateAttendanceIncidentRequestDto request,
        CancellationToken cancellationToken)
    {
        var (studentId, _) = RequireCurrentUser();
        var created = await incidentService.ReportAsync(studentId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.AttendanceAccidentId }, created);
    }

    [Authorize(Roles = "Student")]
    [HttpGet("my")]
    [ProducesResponseType(typeof(PagedResultDto<AttendanceIncidentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<AttendanceIncidentDto>>> GetMyIncidents(
        [FromQuery] AttendanceIncidentQueryParameters query,
        CancellationToken cancellationToken)
    {
        var (studentId, _) = RequireCurrentUser();
        return Ok(await incidentService.GetMyIncidentsAsync(studentId, query, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<AttendanceIncidentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<AttendanceIncidentDto>>> GetAll(
        [FromQuery] AttendanceIncidentQueryParameters query,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await incidentService.GetPagedAsync(query, userId, role, cancellationToken));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(AttendanceIncidentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttendanceIncidentDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await incidentService.GetByIdAsync(id, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPatch("{id:long}/under-review")]
    [ProducesResponseType(typeof(AttendanceIncidentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceIncidentDto>> MarkUnderReview(long id, CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await incidentService.MarkUnderReviewAsync(id, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPost("{id:long}/resolve")]
    [ProducesResponseType(typeof(AttendanceIncidentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceIncidentDto>> Resolve(
        long id,
        [FromBody] ResolveAttendanceIncidentRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await incidentService.ResolveAsync(id, request, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPost("{id:long}/reject")]
    [ProducesResponseType(typeof(AttendanceIncidentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceIncidentDto>> Reject(
        long id,
        [FromBody] ReviewAttendanceIncidentRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await incidentService.RejectAsync(id, request, userId, role, cancellationToken));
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
