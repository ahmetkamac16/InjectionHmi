namespace InjectionHmi.Core.Users;

public enum UserRole
{
    /// <summary>Makinenin başındaki operatör; yalnızca atandığı makinenin istasyonunu kullanır.</summary>
    Operator = 0,

    /// <summary>Vardiya amiri / hat yetkilisi: hattın tüm ekranları.</summary>
    ShiftSupervisor = 1,

    /// <summary>Proses yetkilisi: vardiya amirinin ekranları ve simülasyon kontrolü.</summary>
    ProcessEngineer = 2,

    /// <summary>Yönetici: her şey ve kullanıcı yönetimi.</summary>
    Administrator = 3,
}
