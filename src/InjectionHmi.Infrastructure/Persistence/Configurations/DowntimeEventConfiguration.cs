using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Machines;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class DowntimeEventConfiguration : IEntityTypeConfiguration<DowntimeEvent>
{
    public void Configure(EntityTypeBuilder<DowntimeEvent> builder)
    {
        builder.ToTable("DowntimeEvents");
        builder.HasKey(downtime => downtime.Id);

        builder.Property(downtime => downtime.ReasonAssignedBy).HasMaxLength(64);

        builder.Ignore(downtime => downtime.IsOpen);

        builder.HasOne<Machine>()
            .WithMany()
            .HasForeignKey(downtime => downtime.MachineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<DowntimeReason>()
            .WithMany()
            .HasForeignKey(downtime => downtime.ReasonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(downtime => new { downtime.MachineId, downtime.StartedAt });
    }
}
