using InjectionHmi.Core.Production;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(product => product.Id);

        builder.Property(product => product.Code).HasMaxLength(32).IsRequired();
        builder.Property(product => product.Name).HasMaxLength(128).IsRequired();
        builder.Property(product => product.Material).HasMaxLength(16).IsRequired();

        builder.HasIndex(product => product.Code).IsUnique();
    }
}
