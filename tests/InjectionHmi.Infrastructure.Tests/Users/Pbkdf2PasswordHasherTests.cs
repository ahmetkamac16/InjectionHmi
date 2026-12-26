using InjectionHmi.Core.Users;
using InjectionHmi.Infrastructure.Security;

namespace InjectionHmi.Infrastructure.Tests.Users;

public sealed class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Verify_SameSecret_Succeeds()
    {
        PasswordHash hash = _hasher.Hash("4821");

        Assert.True(_hasher.Verify("4821", hash));
        Assert.False(_hasher.Verify("4822", hash));
    }

    [Fact]
    public void Hash_SameSecretTwice_UsesDifferentSalt()
    {
        PasswordHash first = _hasher.Hash("4821");
        PasswordHash second = _hasher.Hash("4821");

        Assert.NotEqual(first.Salt, second.Salt);
        Assert.NotEqual(first.Hash, second.Hash);
    }

    [Fact]
    public void Verify_CorruptedHash_ReturnsFalse()
    {
        Assert.False(_hasher.Verify("4821", new PasswordHash("not-base64!", "also-not")));
    }
}
