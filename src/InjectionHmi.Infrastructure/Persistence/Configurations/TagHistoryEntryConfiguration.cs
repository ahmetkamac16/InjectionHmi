using InjectionHmi.Core.Tags;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class TagHistoryEntryConfiguration : IEntityTypeConfiguration<TagHistoryEntry>
{
    public void Configure(EntityTypeBuilder<TagHistoryEntry> builder)
    {
        builder.ToTable("TagHistory");
        builder.HasKey(entry => entry.Id);

        builder.HasOne<Tag>()
            .WithMany()
            .HasForeignKey(entry => entry.TagId)
            .OnDelete(DeleteBehavior.Restrict);

        // Trend sorguları: belirli bir tag'in belirli bir zaman aralığı.
        builder.HasIndex(entry => new { entry.TagId, entry.SourceTimestamp });
    }
}
