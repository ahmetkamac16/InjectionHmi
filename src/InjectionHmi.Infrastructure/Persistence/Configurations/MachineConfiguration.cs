using InjectionHmi.Core.Machines;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class MachineConfiguration : IEntityTypeConfiguration<Machine>
{
    public void Configure(EntityTypeBuilder<Machine> builder)
    {
        builder.ToTable("Machines");
        builder.HasKey(machine => machine.Id);

        builder.Property(machine => machine.Code).HasMaxLength(32).IsRequired();
        builder.Property(machine => machine.Name).HasMaxLength(128).IsRequired();
        builder.Property(machine => machine.LineCode).HasMaxLength(32).IsRequired();

        builder.HasIndex(machine => machine.Code).IsUnique();
    }
}
