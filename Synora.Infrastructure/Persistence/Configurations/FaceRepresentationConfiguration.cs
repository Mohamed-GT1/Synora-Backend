using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class FaceRepresentationConfiguration : IEntityTypeConfiguration<FaceRepresentation>
{
    public void Configure(EntityTypeBuilder<FaceRepresentation> builder)
    {
        builder.ToTable("face_representation");

        builder.HasKey(x => x.FaceRepresentationId).HasName("face_representation_pkey");

        builder.Property(x => x.FaceRepresentationId)
            .HasColumnName("face_representation_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(x => x.FaceEmbeddings)
            .HasColumnName("face_embeddings")
            .HasColumnType("jsonb")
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

        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasDatabaseName("face_representation_user_id_key");

        builder.HasOne(x => x.User)
            .WithOne(u => u.FaceRepresentation)
            .HasForeignKey<FaceRepresentation>(x => x.UserId)
            .HasConstraintName("fk_face_user")
            .OnDelete(DeleteBehavior.NoAction);
    }
}
