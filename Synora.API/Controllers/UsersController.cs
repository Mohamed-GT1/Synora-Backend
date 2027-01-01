using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Users;
using Synora.Application.Interfaces;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController(
    IUserService userService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> GetMe(CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await userService.GetByIdAsync(userId, cancellationToken));
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> UpdateMe(
        [FromBody] UpdateOwnProfileRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await userService.UpdateOwnProfileAsync(userId, request, cancellationToken));
    }

    [HttpPost("me/change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangeMyPassword(
        [FromBody] ChangePasswordRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        await userService.ChangePasswordAsync(userId, request, cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Administrator")]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<UserDto>>> GetAll(
        [FromQuery] UserQueryParameters query,
        CancellationToken cancellationToken)
    {
        return Ok(await userService.GetPagedAsync(query, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpGet("pending")]
    [ProducesResponseType(typeof(PagedResultDto<UserDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<UserDto>>> GetPending(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
        {
            throw new BadRequestException("Page must be >= 1 and pageSize must be between 1 and 100.");
        }

        return Ok(await userService.GetPendingAsync(page, pageSize, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetById(long id, CancellationToken cancellationToken)
    {
        return Ok(await userService.GetByIdAsync(id, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Create(
        [FromBody] AdminCreateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await userService.AdminCreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.UserId }, created);
    }

    [Authorize(Roles = "Administrator")]
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Update(
        long id,
        [FromBody] AdminUpdateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await userService.AdminUpdateAsync(id, request, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> UpdateStatus(
        long id,
        [FromBody] UpdateAccountStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await userService.UpdateStatusAsync(id, request.AccountStatus, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost("{id:long}/approve")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Approve(long id, CancellationToken cancellationToken)
    {
        return Ok(await userService.ApproveAsync(id, cancellationToken));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost("{id:long}/reject")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Reject(long id, CancellationToken cancellationToken)
    {
        return Ok(await userService.RejectAsync(id, cancellationToken));
    }

    private long RequireCurrentUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAppException("Authenticated user identity is missing.");
}
