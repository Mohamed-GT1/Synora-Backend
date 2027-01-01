using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Synora.Application.DTOs.Ai;
using Synora.Application.DTOs.Common;
using Synora.Application.Interfaces;
using Synora.Domain.Exceptions;

namespace Synora.API.Controllers;

[ApiController]
[Route("api/ai/conversations")]
[Authorize(Roles = "Student")]
public sealed class AiConversationsController(
    IAiConversationService conversationService,
    ICurrentUserService currentUserService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(AiConversationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AiConversationDto>> Create(
        [FromBody] CreateAiConversationRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        var created = await conversationService.CreateAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.ConversationId }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResultDto<AiConversationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<AiConversationDto>>> GetMyConversations(
        [FromQuery] AiConversationQueryParameters query,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await conversationService.GetMyConversationsAsync(userId, query, cancellationToken));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(AiConversationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AiConversationDto>> GetById(long id, CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await conversationService.GetByIdAsync(id, userId, cancellationToken));
    }

    [HttpPatch("{id:long}")]
    [ProducesResponseType(typeof(AiConversationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AiConversationDto>> Rename(
        long id,
        [FromBody] RenameAiConversationRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await conversationService.RenameAsync(id, userId, request, cancellationToken));
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        await conversationService.DeleteAsync(id, userId, cancellationToken);
        return NoContent();
    }

    [HttpGet("{id:long}/messages")]
    [ProducesResponseType(typeof(PagedResultDto<AiMessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResultDto<AiMessageDto>>> GetMessages(
        long id,
        [FromQuery] AiMessageQueryParameters query,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await conversationService.GetMessagesAsync(id, userId, query, cancellationToken));
    }

    [HttpPost("{id:long}/messages")]
    [ProducesResponseType(typeof(SendAiMessageResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status501NotImplemented)]
    public async Task<ActionResult<SendAiMessageResponseDto>> SendMessage(
        long id,
        [FromBody] SendAiMessageRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        return Ok(await conversationService.SendMessageAsync(id, userId, request, cancellationToken));
    }

    [HttpPost("{id:long}/accept-tasks")]
    [ProducesResponseType(typeof(AcceptAiTasksResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AcceptAiTasksResultDto>> AcceptTasks(
        long id,
        [FromBody] AcceptAiTasksRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        var result = await conversationService.AcceptTasksAsync(id, userId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    private long RequireCurrentUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAppException("Authenticated user identity is missing.");
}
