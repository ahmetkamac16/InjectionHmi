using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Tags;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("Tags");
        builder.HasKey(tag => tag.Id);

        builder.Property(tag => tag.Name).HasMaxLength(64).IsRequired();
        builder.Property(tag => tag.NodeId).HasMaxLength(256).IsRequired();
        builder.Property(tag => tag.Unit).HasMaxLength(16).IsRequired();
        builder.Property(tag => tag.Description).HasMaxLength(256).IsRequired();

        // Hesaplanan özellikler veritabanında tutulmaz.
        builder.Ignore(tag => tag.Limits);
        builder.Ignore(tag => tag.HasInvalidLimits);

        builder.HasOne<Machine>()
            .WithMany()
            .HasForeignKey(tag => tag.MachineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(tag => tag.NodeId).IsUnique();
    }
}
