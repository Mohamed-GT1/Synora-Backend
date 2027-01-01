using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Academic;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/course-offerings")]
[Authorize]
public sealed class CourseOfferingsController(
    ICourseOfferingService courseOfferingService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<CourseOfferingDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<CourseOfferingDto>>> GetAll(
        [FromQuery] CourseOfferingQueryParameters query,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await courseOfferingService.GetPagedAsync(query, userId, role, cancellationToken));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(CourseOfferingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseOfferingDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await courseOfferingService.GetByIdAsync(id, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpGet("{id:long}/students")]
    [ProducesResponseType(typeof(IReadOnlyList<EnrolledStudentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<EnrolledStudentDto>>> GetEnrolledStudents(
        long id,
        [FromQuery] EnrollmentStatus? status,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await courseOfferingService.GetEnrolledStudentsAsync(id, status, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType(typeof(CourseOfferingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseOfferingDto>> Create(
        [FromBody] CreateCourseOfferingRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await courseOfferingService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.OfferingId }, created);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(CourseOfferingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CourseOfferingDto>> Update(
        long id,
        [FromBody] UpdateCourseOfferingRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await courseOfferingService.UpdateAsync(id, request, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPatch("{id:long}/attendance-policy")]
    [ProducesResponseType(typeof(CourseOfferingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CourseOfferingDto>> UpdateAttendancePolicy(
        long id,
        [FromBody] UpdateAttendancePolicyRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await courseOfferingService.UpdateAttendancePolicyAsync(id, request, userId, role, cancellationToken));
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
