using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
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

        // OEE ve hurda sorguları: belirli bir makinenin belirli bir zaman aralığı.
        builder.HasIndex(cycle => new { cycle.MachineId, cycle.CycleEnd });
    }
}
