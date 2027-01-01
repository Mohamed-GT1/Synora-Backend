using Synora.Application.DTOs.Ai;
using Synora.Application.DTOs.Common;

namespace Synora.Application.Interfaces;

public interface IAiConversationService
{
    Task<AiConversationDto> CreateAsync(
        long userId,
        CreateAiConversationRequestDto request,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<AiConversationDto>> GetMyConversationsAsync(
        long userId,
        AiConversationQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<AiConversationDto> GetByIdAsync(
        long conversationId,
        long userId,
        CancellationToken cancellationToken = default);

    Task<AiConversationDto> RenameAsync(
        long conversationId,
        long userId,
        RenameAiConversationRequestDto request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        long conversationId,
        long userId,
        CancellationToken cancellationToken = default);

    Task<PagedResultDto<AiMessageDto>> GetMessagesAsync(
        long conversationId,
        long userId,
        AiMessageQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<SendAiMessageResponseDto> SendMessageAsync(
        long conversationId,
        long userId,
        SendAiMessageRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AcceptAiTasksResultDto> AcceptTasksAsync(
        long conversationId,
        long userId,
        AcceptAiTasksRequestDto request,
        CancellationToken cancellationToken = default);
}
