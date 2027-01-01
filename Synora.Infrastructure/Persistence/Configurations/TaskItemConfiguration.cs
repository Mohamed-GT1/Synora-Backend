using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("task", table =>
        {
            table.HasCheckConstraint(
                "task_source_type_check",
                "source_type = ANY (ARRAY[1, 2])");
            table.HasCheckConstraint(
                "task_priority_check",
                "priority = ANY (ARRAY[1, 2, 3, 4])");
            table.HasCheckConstraint(
                "task_status_check",
                "status = ANY (ARRAY[1, 2, 3, 4])");
            table.HasCheckConstraint(
                "chk_task_dates",
                "due_date IS NULL OR start_date IS NULL OR due_date >= start_date");
            table.HasCheckConstraint(
                "chk_task_estimated_duration",
                "estimated_duration IS NULL OR estimated_duration > 0");
        });

        builder.HasKey(x => x.TaskId).HasName("task_pkey");

        builder.Property(x => x.TaskId)
            .HasColumnName("task_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.StudentId)
            .HasColumnName("student_id")
            .IsRequired();

        builder.Property(x => x.ParentTaskId)
            .HasColumnName("parent_task_id");

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType("text");

        builder.Property(x => x.SourceType)
            .HasColumnName("source_type")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.Priority)
            .HasColumnName("priority")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.StartDate)
            .HasColumnName("start_date")
            .HasColumnType("timestamp without time zone");

        builder.Property(x => x.DueDate)
            .HasColumnName("due_date")
            .HasColumnType("timestamp without time zone");

        builder.Property(x => x.EstimatedDuration)
            .HasColumnName("estimated_duration");

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(x => x.CompletedAt)
            .HasColumnName("completed_at")
            .HasColumnType("timestamp without time zone");

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.HasIndex(x => new { x.StudentId, x.Status, x.DueDate })
            .HasDatabaseName("idx_task_student_status_due");

        builder.HasOne(x => x.Student)
            .WithMany(u => u.Tasks)
            .HasForeignKey(x => x.StudentId)
            .HasConstraintName("fk_task_student")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.ParentTask)
            .WithMany(t => t.SubTasks)
            .HasForeignKey(x => x.ParentTaskId)
            .HasConstraintName("fk_task_parent")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
