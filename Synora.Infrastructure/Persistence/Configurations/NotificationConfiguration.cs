using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notification", table =>
        {
            table.HasCheckConstraint(
                "notification_type_check",
                "type = ANY (ARRAY[1, 2, 3])");
        });

        builder.HasKey(x => x.NotificationId).HasName("notification_pkey");

        builder.Property(x => x.NotificationId)
            .HasColumnName("notification_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(x => x.ReminderId)
            .HasColumnName("reminder_id");

        builder.Property(x => x.Type)
            .HasColumnName("type")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.Message)
            .HasColumnName("message")
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.IsRead)
            .HasColumnName("is_read")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(x => x.SentAt)
            .HasColumnName("sent_at")
            .HasColumnType("timestamp without time zone");

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt })
            .IsDescending(false, false, true)
            .HasDatabaseName("idx_notification_user_read_created");

        builder.HasOne(x => x.User)
            .WithMany(u => u.Notifications)
            .HasForeignKey(x => x.UserId)
            .HasConstraintName("fk_notification_user")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Reminder)
            .WithMany(r => r.Notifications)
            .HasForeignKey(x => x.ReminderId)
            .HasConstraintName("fk_notification_reminder")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
