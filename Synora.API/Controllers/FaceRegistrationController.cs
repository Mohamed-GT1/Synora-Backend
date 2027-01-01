using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Attendance;
using Synora.Application.Interfaces;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/face-registration")]
[Authorize]
public sealed class FaceRegistrationController(
    IFaceRegistrationService faceRegistrationService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType(typeof(FaceRegistrationStatusDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FaceRegistrationStatusDto>> GetMyStatus(CancellationToken cancellationToken)
    {
        var (userId, role) = RequireCurrentUser();
        return Ok(await faceRegistrationService.GetStatusAsync(userId, userId, role, cancellationToken));
    }

    [Authorize(Roles = "Administrator,Professor")]
    [HttpGet("users/{userId:long}/status")]
    [ProducesResponseType(typeof(FaceRegistrationStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FaceRegistrationStatusDto>> GetUserStatus(
        long userId,
        CancellationToken cancellationToken)
    {
        var (currentUserId, role) = RequireCurrentUser();
        return Ok(await faceRegistrationService.GetStatusAsync(userId, currentUserId, role, cancellationToken));
    }

    [Authorize(Roles = "Student")]
    [HttpPost]
    [ProducesResponseType(typeof(FaceRegistrationStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status501NotImplemented)]
    public async Task<ActionResult<FaceRegistrationStatusDto>> RegisterMyFace(
        [FromBody] RegisterFaceRequestDto request,
        CancellationToken cancellationToken)
    {
        var (userId, _) = RequireCurrentUser();
        return Ok(await faceRegistrationService.RegisterAsync(userId, request, cancellationToken));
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
