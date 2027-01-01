using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class LectureScheduleConfiguration : IEntityTypeConfiguration<LectureSchedule>
{
    public void Configure(EntityTypeBuilder<LectureSchedule> builder)
    {
        builder.ToTable("lecture_schedule", table =>
        {
            table.HasCheckConstraint(
                "lecture_schedule_day_of_week_check",
                "day_of_week = ANY (ARRAY[1, 2, 3, 4, 5, 6, 7])");
            table.HasCheckConstraint(
                "chk_schedule_time",
                "end_time > start_time");
            table.HasCheckConstraint(
                "chk_schedule_effective_dates",
                "effective_until IS NULL OR effective_from IS NULL OR effective_until >= effective_from");
        });

        builder.HasKey(x => x.ScheduleId).HasName("lecture_schedule_pkey");

        builder.Property(x => x.ScheduleId)
            .HasColumnName("schedule_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.OfferingId)
            .HasColumnName("offering_id")
            .IsRequired();

        builder.Property(x => x.DayOfWeek)
            .HasColumnName("day_of_week")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.StartTime)
            .HasColumnName("start_time")
            .HasColumnType("time without time zone")
            .IsRequired();

        builder.Property(x => x.EndTime)
            .HasColumnName("end_time")
            .HasColumnType("time without time zone")
            .IsRequired();

        builder.Property(x => x.Room)
            .HasColumnName("room")
            .HasMaxLength(100);

        builder.Property(x => x.EffectiveFrom)
            .HasColumnName("effective_from")
            .HasColumnType("date");

        builder.Property(x => x.EffectiveUntil)
            .HasColumnName("effective_until")
            .HasColumnType("date");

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

        builder.HasOne(x => x.Offering)
            .WithMany(o => o.LectureSchedules)
            .HasForeignKey(x => x.OfferingId)
            .HasConstraintName("fk_schedule_offering")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
