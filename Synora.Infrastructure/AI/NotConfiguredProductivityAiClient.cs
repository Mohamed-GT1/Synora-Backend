using Synora.Application.Interfaces;
using Synora.Domain.Exceptions;

namespace Synora.Infrastructure.AI;

/// <summary>
/// Safe default implementation until the external AI developer supplies the productivity assistant contract.
/// </summary>
public sealed class NotConfiguredProductivityAiClient : IProductivityAiClient
{
    private const string Message =
        "External AI productivity assistant service contract has not been configured yet.";

    public Task<ProductivityAiResponse> SendMessageAsync(
        long userId,
        long conversationId,
        string userMessage,
        IReadOnlyList<AiConversationHistoryItem> history,
        CancellationToken cancellationToken = default)
    {
        throw new FeatureNotConfiguredException(Message);
    }
}
