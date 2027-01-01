using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Persistence.Configurations;

public sealed class LookupRestrictedValueConfiguration : IEntityTypeConfiguration<LookupRestrictedValue>
{
    public void Configure(EntityTypeBuilder<LookupRestrictedValue> builder)
    {
        builder.ToTable("lookup_restricted_values");

        builder.HasKey(x => x.LookupId).HasName("lookup_restricted_values_pkey");

        builder.Property(x => x.LookupId)
            .HasColumnName("lookup_id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.Category)
            .HasColumnName("category")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Value)
            .HasColumnName("value")
            .HasColumnType("smallint")
            .IsRequired();

        builder.Property(x => x.Label)
            .HasColumnName("label")
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(x => new { x.Category, x.Value })
            .IsUnique()
            .HasDatabaseName("uq_lookup_category_value");
    }
}
