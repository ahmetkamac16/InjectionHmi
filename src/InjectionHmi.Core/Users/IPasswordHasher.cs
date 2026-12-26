namespace InjectionHmi.Core.Users;

public interface IPasswordHasher
{
    PasswordHash Hash(string secret);

    /// <summary>Sabit sürede karşılaştırır (zamanlama saldırısına karşı).</summary>
    bool Verify(string secret, PasswordHash hash);
}
