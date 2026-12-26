namespace InjectionHmi.Core.Users;

/// <summary>
/// PIN ya da parolanın tuzlu hash'i (Base64). Düz metin hiçbir yerde saklanmaz.
/// </summary>
public sealed record PasswordHash(string Hash, string Salt)
{
    public override string ToString() => "PasswordHash { *** }";
}
