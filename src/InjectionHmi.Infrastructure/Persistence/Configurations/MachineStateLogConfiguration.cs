using InjectionHmi.Core.Machines;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class MachineStateLogConfiguration : IEntityTypeConfiguration<MachineStateLog>
{
    public void Configure(EntityTypeBuilder<MachineStateLog> builder)
    {
        builder.ToTable("MachineStateLogs");
        builder.HasKey(log => log.Id);

        builder.Ignore(log => log.IsOpen);

        builder.HasOne<Machine>()
            .WithMany()
            .HasForeignKey(log => log.MachineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(log => new { log.MachineId, log.StartedAt });
    }
}
