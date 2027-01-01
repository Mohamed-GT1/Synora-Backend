using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class CourseOfferingConfiguration : IEntityTypeConfiguration<CourseOffering>
{
    public void Configure(EntityTypeBuilder<CourseOffering> builder)
    {
        builder.ToTable("course_offering", table =>
        {
            table.HasCheckConstraint(
                "course_offering_offering_status_check",
                "offering_status = ANY (ARRAY[1, 2, 3, 4])");
            table.HasCheckConstraint(
                "chk_offering_late_threshold",
                "late_threshold_minutes IS NULL OR (late_threshold_minutes >= 0 AND late_threshold_minutes <= 180)");
        });

        builder.HasKey(x => x.OfferingId).HasName("course_offering_pkey");

        builder.Property(x => x.OfferingId)
            .HasColumnName("offering_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.CourseId)
            .HasColumnName("course_id")
            .IsRequired();

        builder.Property(x => x.ProfessorId)
            .HasColumnName("professor_id")
            .IsRequired();

        builder.Property(x => x.AcademicYear)
            .HasColumnName("academic_year")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Semester)
            .HasColumnName("semester")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Group)
            .HasColumnName("group_name")
            .HasMaxLength(20)
            .HasDefaultValue("1")
            .IsRequired();

        builder.Property(x => x.Room)
            .HasColumnName("room")
            .HasMaxLength(100);

        builder.Property(x => x.LateThresholdMinutes)
            .HasColumnName("late_threshold_minutes");

        builder.Property(x => x.OfferingStatus)
            .HasColumnName("offering_status")
            .HasColumnType("smallint")
            .IsRequired();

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

        builder.HasIndex(x => new { x.CourseId, x.AcademicYear, x.Semester, x.Group })
            .IsUnique()
            .HasDatabaseName("uq_offering_course_term_group");

        builder.HasOne(x => x.Course)
            .WithMany(c => c.Offerings)
            .HasForeignKey(x => x.CourseId)
            .HasConstraintName("fk_offering_course")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Professor)
            .WithMany(u => u.ManagedOfferings)
            .HasForeignKey(x => x.ProfessorId)
            .HasConstraintName("fk_offering_professor")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
