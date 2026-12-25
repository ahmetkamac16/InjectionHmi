using InjectionHmi.Core.Downtime;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class DowntimeReasonConfiguration : IEntityTypeConfiguration<DowntimeReason>
{
    public void Configure(EntityTypeBuilder<DowntimeReason> builder)
    {
        builder.ToTable("DowntimeReasons");
        builder.HasKey(reason => reason.Id);

        builder.Property(reason => reason.Code).HasMaxLength(32).IsRequired();
        builder.Property(reason => reason.Name).HasMaxLength(64).IsRequired();

        builder.Ignore(reason => reason.IsPlanned);

        builder.HasIndex(reason => reason.Code).IsUnique();
    }
}
