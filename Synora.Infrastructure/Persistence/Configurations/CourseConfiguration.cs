using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("course");

        builder.HasKey(x => x.CourseId).HasName("course_pkey");

        builder.Property(x => x.CourseId)
            .HasColumnName("course_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.CourseCode)
            .HasColumnName("course_code")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.CourseName)
            .HasColumnName("course_name")
            .HasMaxLength(255)
            .IsRequired();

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

        builder.HasIndex(x => x.CourseCode)
            .IsUnique()
            .HasDatabaseName("course_course_code_key");
    }
}
