using InjectionHmi.Core.Users;

namespace InjectionHmi.WinForms.Hosting;

/// <summary>
/// Uygulamada giriş yapmış kullanıcı. Kayıtlara (alarm onayı, duruş sebebi, hurda) bu kullanıcının
/// adı yazılır; ekranlar ve menüler yetkileri buradan sorar.
/// </summary>
internal sealed class UserSessionContext
{
    public UserSession? Current { get; private set; }

    public bool IsSignedIn => Current is not null;

    /// <summary>Kayıtlara yazılan (kurgu) kullanıcı adı; giriş yoksa exception fırlatır.</summary>
    public string UserName => Current?.UserName ?? throw new InvalidOperationException("No user is signed in.");

    public string DisplayName => Current?.DisplayName ?? string.Empty;

    public event EventHandler? SessionChanged;

    public bool Has(Permission permission) => Current?.Has(permission) == true;

    public void SignIn(UserSession session)
    {
        ArgumentNullException.ThrowIfNull(session);

        Current = session;
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SignOut()
    {
        if (Current is null)
        {
            return;
        }

        Current = null;
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }
}
