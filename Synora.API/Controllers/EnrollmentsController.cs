using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Academic;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/enrollments")]
[Authorize]
public sealed class EnrollmentsController(
    IEnrollmentService enrollmentService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [Authorize(Roles = "Student")]
    [HttpPost]
    [ProducesResponseType(typeof(EnrollmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EnrollmentDto>> RequestEnrollment(
        [FromBody] CreateEnrollmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, _) = RequireCurrentUser();
        var created = await enrollmentService.RequestEnrollmentAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.EnrollmentId }, created);
    }

    [Authorize(Roles = "Student")]
    [HttpGet("my")]
    [ProducesResponseType(typeof(PagedResultDto<EnrollmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<EnrollmentDto>>> GetMyEnrollments(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] EnrollmentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            throw new BadRequestException("Page must be >= 1 and pageSize must be between 1 and 100.");

        var (userId, _) = RequireCurrentUser();
        return Ok(await enrollmentService.GetMyEnrollmentsAsync(userId, page, pageSize, status, cancellationToken));
    }

    [Authorize(Roles = "Student")]
    [HttpPost("{id:long}/withdraw")]
    [ProducesResponseType(typeof(EnrollmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EnrollmentDto>> Withdraw(long id, CancellationToken cancellationToken)
    {
        var (userId, _) = RequireCurrentUser();
        return Ok(await enrollmentService.WithdrawAsync(id, userId, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<EnrollmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<EnrollmentDto>>> GetAll(
        [FromQuery] EnrollmentQueryParameters query,
        CancellationToken cancellationToken)
    {
        return Ok(await enrollmentService.GetPagedAsync(query, cancellationToken));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(EnrollmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EnrollmentDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await enrollmentService.GetByIdAsync(id, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost("{id:long}/approve")]
    [ProducesResponseType(typeof(EnrollmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EnrollmentDto>> Approve(long id, CancellationToken cancellationToken)
    {
        var (adminUserId, _) = RequireCurrentUser();
        return Ok(await enrollmentService.ApproveAsync(id, adminUserId, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost("{id:long}/reject")]
    [ProducesResponseType(typeof(EnrollmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EnrollmentDto>> Reject(long id, CancellationToken cancellationToken)
    {
        var (adminUserId, _) = RequireCurrentUser();
        return Ok(await enrollmentService.RejectAsync(id, adminUserId, cancellationToken));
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
