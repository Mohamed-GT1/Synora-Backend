using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class AttendanceIncidentConfiguration : IEntityTypeConfiguration<AttendanceIncident>
{
    public void Configure(EntityTypeBuilder<AttendanceIncident> builder)
    {
        builder.ToTable("attendance_accident", table =>
        {
            table.HasCheckConstraint(
                "attendance_accident_incident_type_check",
                "incident_type = ANY (ARRAY[1, 2, 3, 4])");
            table.HasCheckConstraint(
                "attendance_accident_status_check",
                "status = ANY (ARRAY[1, 2, 3, 4])");
            table.HasCheckConstraint(
                "chk_accident_resolution_date",
                "resolved_at IS NULL OR resolved_at >= reported_at");
        });

        builder.HasKey(x => x.AttendanceAccidentId).HasName("attendance_accident_pkey");

        builder.Property(x => x.AttendanceAccidentId)
            .HasColumnName("attendance_accident_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.SessionId)
            .HasColumnName("session_id")
            .IsRequired();

        builder.Property(x => x.StudentId)
            .HasColumnName("student_id")
            .IsRequired();

        builder.Property(x => x.ResolvedBy)
            .HasColumnName("resolved_by");

        builder.Property(x => x.IncidentType)
            .HasColumnName("incident_type")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.Description)
            .HasColumnName("description")
            .HasColumnType("text");

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.ReportedAt)
            .HasColumnName("reported_at")
            .HasColumnType("timestamp without time zone")
            .HasDefaultValueSql("CURRENT_TIMESTAMP")
            .IsRequired();

        builder.Property(x => x.ResolvedAt)
            .HasColumnName("resolved_at")
            .HasColumnType("timestamp without time zone");

        builder.Property(x => x.ResolutionNotes)
            .HasColumnName("resolution_notes")
            .HasColumnType("text");

        builder.HasOne(x => x.Session)
            .WithMany(s => s.AttendanceIncidents)
            .HasForeignKey(x => x.SessionId)
            .HasConstraintName("fk_accident_session")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Student)
            .WithMany(u => u.ReportedIncidents)
            .HasForeignKey(x => x.StudentId)
            .HasConstraintName("fk_accident_student")
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Resolver)
            .WithMany(u => u.ResolvedIncidents)
            .HasForeignKey(x => x.ResolvedBy)
            .HasConstraintName("fk_accident_resolver")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
