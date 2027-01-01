using Synora.Application.DTOs.Ai;
using Synora.Domain.Enums;

namespace Synora.Application.Interfaces;

/// <summary>
/// Minimal context item passed to the external AI productivity assistant.
/// Intentionally avoids sending unnecessary personal information.
/// </summary>
public sealed record AiConversationHistoryItem(
    MessageSenderType SenderType,
    string Content,
    DateTime CreatedAt);

public sealed record ProductivityAiResponse(
    string ReplyMessage,
    IReadOnlyList<SuggestedTaskDto> SuggestedTasks);

/// <summary>
/// Abstraction over the separately developed AI productivity assistant service.
/// Replace the default NotConfiguredProductivityAiClient once the AI team supplies the API contract.
/// </summary>
public interface IProductivityAiClient
{
    Task<ProductivityAiResponse> SendMessageAsync(
        long userId,
        long conversationId,
        string userMessage,
        IReadOnlyList<AiConversationHistoryItem> history,
        CancellationToken cancellationToken = default);
}
