using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Academic;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/lecture-sessions")]
[Authorize]
public sealed class LectureSessionsController(
    ILectureSessionService lectureSessionService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<LectureSessionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<LectureSessionDto>>> GetAll(
        [FromQuery] LectureSessionQueryParameters query,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await lectureSessionService.GetPagedAsync(query, userId, role, cancellationToken));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(LectureSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LectureSessionDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await lectureSessionService.GetByIdAsync(id, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPost]
    [ProducesResponseType(typeof(LectureSessionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LectureSessionDto>> Create(
        [FromBody] CreateLectureSessionRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        var created = await lectureSessionService.CreateAsync(request, userId, role, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.SessionId }, created);
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(LectureSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LectureSessionDto>> Update(
        long id,
        [FromBody] UpdateLectureSessionRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await lectureSessionService.UpdateAsync(id, request, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(LectureSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LectureSessionDto>> UpdateStatus(
        long id,
        [FromBody] UpdateLectureSessionStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await lectureSessionService.UpdateStatusAsync(id, request.Status, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPost("generate")]
    [ProducesResponseType(typeof(GenerateLectureSessionsResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GenerateLectureSessionsResultDto>> Generate(
        [FromBody] GenerateLectureSessionsRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await lectureSessionService.GenerateFromScheduleAsync(request, userId, role, cancellationToken));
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
