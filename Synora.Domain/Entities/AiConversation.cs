namespace Synora.Domain.Entities;

public class AiConversation
{
    public long ConversationId { get; set; }
    public long UserId { get; set; }
    public string? Title { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
    public ICollection<AiMessage> Messages { get; set; } = [];
}
