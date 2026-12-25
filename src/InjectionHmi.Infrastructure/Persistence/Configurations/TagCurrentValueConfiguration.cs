using InjectionHmi.Core.Tags;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class TagCurrentValueConfiguration : IEntityTypeConfiguration<TagCurrentValue>
{
    public void Configure(EntityTypeBuilder<TagCurrentValue> builder)
    {
        builder.ToTable("TagCurrentValues");

        // Her tag için tek satır: anahtar doğrudan TagId'dir.
        builder.HasKey(value => value.TagId);
        builder.Property(value => value.TagId).ValueGeneratedNever();

        builder.HasOne<Tag>()
            .WithOne()
            .HasForeignKey<TagCurrentValue>(value => value.TagId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
