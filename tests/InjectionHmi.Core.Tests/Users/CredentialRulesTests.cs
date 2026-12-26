using InjectionHmi.Core.Users;

namespace InjectionHmi.Core.Tests.Users;

public sealed class CredentialRulesTests
{
    [Theory]
    [InlineData("1234", true)]
    [InlineData("123456", true)]
    [InlineData("123", false)]
    [InlineData("1234567", false)]
    [InlineData("12a4", false)]
    public void ValidatePin_OnlyFourToSixDigits(string pin, bool expected)
    {
        Assert.Equal(expected, CredentialRules.ValidatePin(pin).IsSuccess);
    }

    [Theory]
    [InlineData("short", false)]
    [InlineData("        ", false)]
    [InlineData("long-enough", true)]
    public void ValidatePassword_NeedsMinimumLength(string password, bool expected)
    {
        Assert.Equal(expected, CredentialRules.ValidatePassword(password).IsSuccess);
    }

    [Fact]
    public void ValidateSecret_OperatorUsesPinRules()
    {
        Assert.True(CredentialRules.ValidateSecret(UserRole.Operator, "1234").IsSuccess);
        Assert.False(CredentialRules.ValidateSecret(UserRole.ShiftSupervisor, "1234").IsSuccess);
    }
}
