using InjectionHmi.Core.Shifts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class ShiftConfiguration : IEntityTypeConfiguration<Shift>
{
    public void Configure(EntityTypeBuilder<Shift> builder)
    {
        builder.ToTable("Shifts");
        builder.HasKey(shift => shift.Id);

        builder.Property(shift => shift.Code).HasMaxLength(16).IsRequired();
        builder.Property(shift => shift.Name).HasMaxLength(64).IsRequired();

        builder.Ignore(shift => shift.CrossesMidnight);
        builder.Ignore(shift => shift.Duration);

        builder.HasIndex(shift => shift.Code).IsUnique();
    }
}
