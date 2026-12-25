using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.WorkOrders;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class WorkOrderConfiguration : IEntityTypeConfiguration<WorkOrder>
{
    public void Configure(EntityTypeBuilder<WorkOrder> builder)
    {
        builder.ToTable("WorkOrders");
        builder.HasKey(order => order.Id);

        builder.Property(order => order.OrderNumber).HasMaxLength(32).IsRequired();

        builder.Ignore(order => order.RemainingQuantity);
        builder.Ignore(order => order.IsQuantityReached);

        builder.HasOne<Machine>()
            .WithMany()
            .HasForeignKey(order => order.MachineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(order => order.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(order => order.OrderNumber).IsUnique();

        // Makinenin aktif ve sıradaki iş emri sorguları.
        builder.HasIndex(order => new { order.MachineId, order.Status });
    }
}
