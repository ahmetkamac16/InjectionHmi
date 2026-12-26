namespace InjectionHmi.Core.Users;

/// <summary>
/// Ekranlar ve komutlar rol adına değil yetkiye bakar; rol–yetki eşleşmesi tek yerdedir
/// (<see cref="RolePermissions"/>).
/// </summary>
public enum Permission
{
    /// <summary>Hat genel bakış, makine detayı ve alarm özeti.</summary>
    ViewLine = 1,

    /// <summary>Herhangi bir makinenin operatör istasyonunu açmak.</summary>
    ViewAllStations = 2,

    AcknowledgeAlarms = 10,

    EnterDowntimeReason = 11,

    EnterManualScrap = 12,

    /// <summary>Simülasyon menüsü: hız, arıza senaryoları, makine durumu.</summary>
    ControlSimulation = 20,

    ManageUsers = 30,
}
