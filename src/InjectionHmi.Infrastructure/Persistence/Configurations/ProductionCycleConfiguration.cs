using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.WorkOrders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class ProductionCycleConfiguration : IEntityTypeConfiguration<ProductionCycle>
{
    public void Configure(EntityTypeBuilder<ProductionCycle> builder)
    {
        builder.ToTable("ProductionCycles");
        builder.HasKey(cycle => cycle.Id);

        builder.HasOne<Machine>()
            .WithMany()
            .HasForeignKey(cycle => cycle.MachineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<WorkOrder>()
            .WithMany()
            .HasForeignKey(cycle => cycle.WorkOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(cycle => cycle.WorkOrderId);

        // OEE ve hurda sorguları: belirli bir makinenin belirli bir zaman aralığı.
        builder.HasIndex(cycle => new { cycle.MachineId, cycle.CycleEnd });
    }
}
