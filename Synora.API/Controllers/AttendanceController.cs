using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Attendance;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/attendance")]
[Authorize]
public sealed class AttendanceController(
    IAttendanceService attendanceService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [Authorize(Roles = "Student")]
    [HttpPost("verify")]
    [ProducesResponseType(typeof(AttendanceRecordDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status501NotImplemented)]
    public async Task<ActionResult<AttendanceRecordDto>> CheckInWithFace(
        [FromBody] FaceCheckInRequestDto request,
        CancellationToken cancellationToken)
    {
        var (studentId, _) = RequireCurrentUser();
        var record = await attendanceService.CheckInWithFaceAsync(studentId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, record);
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPost("manual")]
    [ProducesResponseType(typeof(AttendanceRecordDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AttendanceRecordDto>> CreateManual(
        [FromBody] CreateManualAttendanceRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        var record = await attendanceService.CreateManualAsync(request, userId, role, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, record);
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpPut("{id:long}/correct")]
    [ProducesResponseType(typeof(AttendanceRecordDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttendanceRecordDto>> Correct(
        long id,
        [FromBody] CorrectAttendanceRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await attendanceService.CorrectAsync(id, request, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Student")]
    [HttpGet("my")]
    [ProducesResponseType(typeof(PagedResultDto<AttendanceRecordDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<AttendanceRecordDto>>> GetMyRecords(
        [FromQuery] AttendanceQueryParameters query,
        CancellationToken cancellationToken)
    {
        var (studentId, _) = RequireCurrentUser();
        return Ok(await attendanceService.GetMyRecordsAsync(studentId, query, cancellationToken));
    }

    [Authorize(Roles = "Student")]
    [HttpGet("statistics/my")]
    [ProducesResponseType(typeof(AttendanceStatisticsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AttendanceStatisticsDto>> GetMyStatistics(
        [FromQuery] long? offeringId,
        CancellationToken cancellationToken)
    {
        var (studentId, _) = RequireCurrentUser();
        return Ok(await attendanceService.GetMyStatisticsAsync(studentId, offeringId, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpGet("session/{sessionId:long}")]
    [ProducesResponseType(typeof(IReadOnlyList<AttendanceRecordDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<AttendanceRecordDto>>> GetBySession(
        long sessionId,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await attendanceService.GetBySessionAsync(sessionId, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpGet("offering/{offeringId:long}")]
    [ProducesResponseType(typeof(PagedResultDto<AttendanceRecordDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResultDto<AttendanceRecordDto>>> GetByOffering(
        long offeringId,
        [FromQuery] AttendanceQueryParameters query,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await attendanceService.GetByOfferingAsync(offeringId, query, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpGet("statistics/offering/{offeringId:long}")]
    [ProducesResponseType(typeof(AttendanceStatisticsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttendanceStatisticsDto>> GetOfferingStatistics(
        long offeringId,
        CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await attendanceService.GetOfferingStatisticsAsync(offeringId, userId, role, cancellationToken));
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
