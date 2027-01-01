using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class AiConversationConfiguration : IEntityTypeConfiguration<AiConversation>
{
    public void Configure(EntityTypeBuilder<AiConversation> builder)
    {
        builder.ToTable("ai_conversation");

        builder.HasKey(x => x.ConversationId).HasName("ai_conversation_pkey");

        builder.Property(x => x.ConversationId)
            .HasColumnName("conversation_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(255);

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasIndex(x => new { x.UserId, x.UpdatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("idx_ai_conversation_user_updated");

        builder.HasOne(x => x.User)
            .WithMany(u => u.AiConversations)
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_conversation_user")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
