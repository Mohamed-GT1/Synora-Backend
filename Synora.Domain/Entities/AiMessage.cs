using Synora.Domain.Enums;

namespace Synora.Domain.Entities;

public class AiMessage
{
    public long MessageId { get; set; }
    public long ConversationId { get; set; }
    public MessageSenderType SenderType { get; set; }
    public string MessageContent { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public AiConversation Conversation { get; set; } = null!;
}
