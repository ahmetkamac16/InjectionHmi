using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Tags;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class AlarmDefinitionConfiguration : IEntityTypeConfiguration<AlarmDefinition>
{
    public void Configure(EntityTypeBuilder<AlarmDefinition> builder)
    {
        builder.ToTable("AlarmDefinitions");
        builder.HasKey(alarm => alarm.Id);

        builder.Property(alarm => alarm.Code).HasMaxLength(64).IsRequired();
        builder.Property(alarm => alarm.Message).HasMaxLength(256).IsRequired();
        builder.Property(alarm => alarm.OperatorAction).HasMaxLength(512).IsRequired();

        builder.Ignore(alarm => alarm.Delay);

        builder.HasOne<Tag>()
            .WithMany()
            .HasForeignKey(alarm => alarm.TagId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(alarm => alarm.Code).IsUnique();
    }
}
