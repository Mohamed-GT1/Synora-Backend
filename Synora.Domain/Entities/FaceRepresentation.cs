namespace Synora.Domain.Entities;

public class FaceRepresentation
{
    public long FaceRepresentationId { get; set; }
    public long UserId { get; set; }
    public string FaceEmbeddings { get; set; } = "{}";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
}
