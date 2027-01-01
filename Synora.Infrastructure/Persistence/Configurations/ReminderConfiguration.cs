using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class ReminderConfiguration : IEntityTypeConfiguration<Reminder>
{
    public void Configure(EntityTypeBuilder<Reminder> builder)
    {
        builder.ToTable("reminder", table =>
        {
            table.HasCheckConstraint(
                "reminder_reminder_status_check",
                "reminder_status = ANY (ARRAY[1, 2, 3])");
        });

        builder.HasKey(x => x.ReminderId).HasName("reminder_pkey");

        builder.Property(x => x.ReminderId)
            .HasColumnName("reminder_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.StudentId)
            .HasColumnName("student_id")
            .IsRequired();

        builder.Property(x => x.TaskId)
            .HasColumnName("task_id");

        builder.Property(x => x.SessionId)
            .HasColumnName("session_id");

        builder.Property(x => x.ReminderDatetime)
            .HasColumnName("reminder_datetime")
            .HasColumnType("timestamp without time zone")
            .IsRequired();

        builder.Property(x => x.ReminderStatus)
            .HasColumnName("reminder_status")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(255);

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType("text");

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

        builder.HasIndex(x => new { x.ReminderDatetime, x.ReminderId })
            .HasFilter("reminder_status = 1")
            .HasDatabaseName("idx_reminder_due_scheduled");

        builder.HasOne(x => x.Student)
            .WithMany(u => u.Reminders)
            .HasForeignKey(x => x.StudentId)
            .HasConstraintName("fk_reminder_student")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Task)
            .WithMany(t => t.Reminders)
            .HasForeignKey(x => x.TaskId)
            .HasConstraintName("fk_reminder_task")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Session)
            .WithMany(s => s.Reminders)
            .HasForeignKey(x => x.SessionId)
            .HasConstraintName("fk_reminder_session")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
