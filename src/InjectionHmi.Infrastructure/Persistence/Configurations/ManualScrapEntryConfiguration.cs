using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.WorkOrders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class ManualScrapEntryConfiguration : IEntityTypeConfiguration<ManualScrapEntry>
{
    public void Configure(EntityTypeBuilder<ManualScrapEntry> builder)
    {
        builder.ToTable("ManualScrapEntries");
        builder.HasKey(entry => entry.Id);

        builder.Property(entry => entry.RecordedBy).HasMaxLength(64).IsRequired();

        builder.HasOne<Machine>()
            .WithMany()
            .HasForeignKey(entry => entry.MachineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<WorkOrder>()
            .WithMany()
            .HasForeignKey(entry => entry.WorkOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        // Vardiya OEE'sindeki kalite hesabı için zaman aralığı sorgusu.
        builder.HasIndex(entry => new { entry.MachineId, entry.RecordedAt });
    }
}
