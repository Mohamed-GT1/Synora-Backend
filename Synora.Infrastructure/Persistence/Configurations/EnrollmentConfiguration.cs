using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.ToTable("enrollment", table =>
        {
            table.HasCheckConstraint(
                "enrollment_enrollment_status_check",
                "enrollment_status = ANY (ARRAY[1, 2, 3, 4])");
            table.HasCheckConstraint(
                "chk_enrollment_review_date",
                "reviewed_at IS NULL OR reviewed_at >= requested_at");
        });

        builder.HasKey(x => x.EnrollmentId).HasName("enrollment_pkey");

        builder.Property(x => x.EnrollmentId)
            .HasColumnName("enrollment_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.StudentId)
            .HasColumnName("student_id")
            .IsRequired();

        builder.Property(x => x.OfferingId)
            .HasColumnName("offering_id")
            .IsRequired();

        builder.Property(x => x.ReviewedBy)
            .HasColumnName("reviewed_by");

        builder.Property(x => x.EnrollmentStatus)
            .HasColumnName("enrollment_status")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.RequestedAt)
            .HasColumnName("requested_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(x => x.ReviewedAt)
            .HasColumnName("reviewed_at")
            .HasColumnType("timestamp without time zone");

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

        builder.HasIndex(x => new { x.StudentId, x.OfferingId })
            .IsUnique()
            .HasDatabaseName("uq_enrollment_student_offering");

        builder.HasOne(x => x.Student)
            .WithMany(u => u.Enrollments)
            .HasForeignKey(x => x.StudentId)
            .HasConstraintName("fk_enrollment_student")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Offering)
            .WithMany(o => o.Enrollments)
            .HasForeignKey(x => x.OfferingId)
            .HasConstraintName("fk_enrollment_offering")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Reviewer)
            .WithMany(u => u.ReviewedEnrollments)
            .HasForeignKey(x => x.ReviewedBy)
            .HasConstraintName("fk_enrollment_reviewer")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
