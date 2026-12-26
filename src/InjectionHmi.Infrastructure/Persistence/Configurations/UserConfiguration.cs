using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InjectionHmi.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    private const int MaxCredentialLength = 128;

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(user => user.Id);

        builder.Property(user => user.UserName).HasMaxLength(CredentialRules.MaxUserNameLength).IsRequired();
        builder.Property(user => user.DisplayName).HasMaxLength(CredentialRules.MaxDisplayNameLength).IsRequired();
        builder.Property(user => user.CredentialHash).HasMaxLength(MaxCredentialLength).IsRequired();
        builder.Property(user => user.CredentialSalt).HasMaxLength(MaxCredentialLength).IsRequired();

        builder.Ignore(user => user.Credential);

        builder.HasOne<Machine>()
            .WithMany()
            .HasForeignKey(user => user.AssignedMachineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(user => user.UserName).IsUnique();
    }
}
