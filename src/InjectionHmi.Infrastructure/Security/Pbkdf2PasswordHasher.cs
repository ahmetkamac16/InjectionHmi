using System.Security.Cryptography;
using System.Text;
using InjectionHmi.Core.Users;

namespace InjectionHmi.Infrastructure.Security;

/// <summary>
/// PIN ve parolaları PBKDF2 (HMAC-SHA256, rastgele tuz) ile hash'ler. Yalnızca .NET'in kendi
/// kriptografi kütüphanesi kullanılır.
/// </summary>
internal sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;

    // Girişte hissedilir gecikme olmadan kaba kuvvet denemelerini yavaşlatacak tur sayısı.
    private const int Iterations = 100_000;

    private static readonly HashAlgorithmName _algorithm = HashAlgorithmName.SHA256;

    public PasswordHash Hash(string secret)
    {
        ArgumentException.ThrowIfNullOrEmpty(secret);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Derive(secret, salt);

        return new PasswordHash(Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public bool Verify(string secret, PasswordHash hash)
    {
        ArgumentNullException.ThrowIfNull(hash);

        if (string.IsNullOrEmpty(secret))
        {
            return false;
        }

        byte[] salt;
        byte[] expected;

        try
        {
            salt = Convert.FromBase64String(hash.Salt);
            expected = Convert.FromBase64String(hash.Hash);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] actual = Derive(secret, salt);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static byte[] Derive(string secret, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(secret), salt, Iterations, _algorithm, HashSize);
}
