using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class LectureSessionConfiguration : IEntityTypeConfiguration<LectureSession>
{
    public void Configure(EntityTypeBuilder<LectureSession> builder)
    {
        builder.ToTable("lecture_session", table =>
        {
            table.HasCheckConstraint(
                "lecture_session_status_check",
                "status = ANY (ARRAY[1, 2, 3, 4])");
            table.HasCheckConstraint(
                "chk_session_time",
                "end_datetime > start_datetime");
        });

        builder.HasKey(x => x.SessionId).HasName("lecture_session_pkey");

        builder.Property(x => x.SessionId)
            .HasColumnName("session_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.ScheduleId)
            .HasColumnName("schedule_id");

        builder.Property(x => x.OfferingId)
            .HasColumnName("offering_id")
            .IsRequired();

        builder.Property(x => x.SessionDate)
            .HasColumnName("session_date")
            .HasColumnType("date")
            .IsRequired();

        builder.Property(x => x.StartDatetime)
            .HasColumnName("start_datetime")
            .HasColumnType("timestamp without time zone")
            .IsRequired();

        builder.Property(x => x.EndDatetime)
            .HasColumnName("end_datetime")
            .HasColumnType("timestamp without time zone")
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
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

        builder.HasIndex(x => new { x.OfferingId, x.StartDatetime })
            .IsUnique()
            .HasDatabaseName("uq_session_offering_start");

        builder.HasOne(x => x.Schedule)
            .WithMany(s => s.LectureSessions)
            .HasForeignKey(x => x.ScheduleId)
            .HasConstraintName("fk_session_schedule")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Offering)
            .WithMany(o => o.LectureSessions)
            .HasForeignKey(x => x.OfferingId)
            .HasConstraintName("fk_session_offering")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
