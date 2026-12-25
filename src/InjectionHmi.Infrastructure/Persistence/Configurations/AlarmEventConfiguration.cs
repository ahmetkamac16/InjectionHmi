using InjectionHmi.Core.Alarms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class AlarmEventConfiguration : IEntityTypeConfiguration<AlarmEvent>
{
    public void Configure(EntityTypeBuilder<AlarmEvent> builder)
    {
        builder.ToTable("AlarmEvents");
        builder.HasKey(alarm => alarm.Id);

        builder.Property(alarm => alarm.AcknowledgedBy).HasMaxLength(64);

        builder.Ignore(alarm => alarm.IsActive);
        builder.Ignore(alarm => alarm.IsAcknowledged);
        builder.Ignore(alarm => alarm.IsShownInAlarmList);

        builder.HasOne<AlarmDefinition>()
            .WithMany()
            .HasForeignKey(alarm => alarm.AlarmDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Alarm listesi sorgusu: kapanmamış alarmlar, en yeniden eskiye.
        builder.HasIndex(alarm => new { alarm.State, alarm.RaisedAt });
    }
}
