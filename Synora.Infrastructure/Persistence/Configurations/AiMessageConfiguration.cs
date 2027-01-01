using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class AiMessageConfiguration : IEntityTypeConfiguration<AiMessage>
{
    public void Configure(EntityTypeBuilder<AiMessage> builder)
    {
        builder.ToTable("ai_message", table =>
        {
            table.HasCheckConstraint(
                "ai_message_sender_type_check",
                "sender_type = ANY (ARRAY[1, 2])");
        });

        builder.HasKey(x => x.MessageId).HasName("ai_message_pkey");

        builder.Property(x => x.MessageId)
            .HasColumnName("message_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.ConversationId)
            .HasColumnName("conversation_id")
            .IsRequired();

        builder.Property(x => x.SenderType)
            .HasColumnName("sender_type")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.MessageContent)
            .HasColumnName("message_content")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasIndex(x => new { x.ConversationId, x.CreatedAt, x.MessageId })
            .HasDatabaseName("idx_ai_message_conversation_created");

        builder.HasOne(x => x.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(x => x.ConversationId)
            .HasConstraintName("fk_message_conversation")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
