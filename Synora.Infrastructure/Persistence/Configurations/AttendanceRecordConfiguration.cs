using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("attendance_record", table =>
        {
            table.HasCheckConstraint(
                "attendance_record_attendance_status_check",
                "attendance_status = ANY (ARRAY[1, 2, 3, 4])");
            table.HasCheckConstraint(
                "attendance_record_verification_method_check",
                "verification_method = ANY (ARRAY[1, 2])");
            table.HasCheckConstraint(
                "chk_attendance_presence_percentage",
                "presence_percentage IS NULL OR (presence_percentage >= 0 AND presence_percentage <= 100)");
        });

        builder.HasKey(x => x.AttendanceRecordId).HasName("attendance_record_pkey");

        builder.Property(x => x.AttendanceRecordId)
            .HasColumnName("attendance_record_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.SessionId)
            .HasColumnName("session_id")
            .IsRequired();

        builder.Property(x => x.StudentId)
            .HasColumnName("student_id")
            .IsRequired();

        builder.Property(x => x.ManuallyModifiedByUserId)
            .HasColumnName("manually_modified_by_user_id");

        builder.Property(x => x.AttendanceStatus)
            .HasColumnName("attendance_status")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.VerificationMethod)
            .HasColumnName("verification_method")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.CheckInTime)
            .HasColumnName("check_in_time")
            .HasColumnType("timestamp without time zone");

        builder.Property(x => x.PresencePercentage)
            .HasColumnName("presence_percentage")
            .HasColumnType("numeric(5,2)");

        builder.Property(x => x.ModificationReason)
            .HasColumnName("modification_reason")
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

        builder.HasIndex(x => new { x.SessionId, x.StudentId })
            .IsUnique()
            .HasDatabaseName("uq_attendance_session_student");

        builder.HasOne(x => x.Session)
            .WithMany(s => s.AttendanceRecords)
            .HasForeignKey(x => x.SessionId)
            .HasConstraintName("fk_attendance_session")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Student)
            .WithMany(u => u.AttendanceRecords)
            .HasForeignKey(x => x.StudentId)
            .HasConstraintName("fk_attendance_student")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.ManuallyModifiedByUser)
            .WithMany(u => u.ModifiedAttendanceRecords)
            .HasForeignKey(x => x.ManuallyModifiedByUserId)
            .HasConstraintName("fk_attendance_modifier")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
