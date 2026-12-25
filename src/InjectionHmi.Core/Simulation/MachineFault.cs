namespace InjectionHmi.Core.Simulation;

/// <summary>
/// Simülatörde bir makineye enjekte edilebilen arıza senaryoları.
/// </summary>
public enum MachineFault
{
    None = 0,

    /// <summary>Çek valf aşınması: yastık her çevrimde biraz azalır, sonunda eksik baskı oluşur.</summary>
    CheckValveWear = 1,

    /// <summary>Kalıp sıcaklık ünitesi (TCU) arızası: kalıp sıcaklığı yavaşça yükselir.</summary>
    MoldTemperatureControllerFailure = 2,

    /// <summary>Soğutma arızası: hidrolik yağ ısınır, çevrim süresi uzar.</summary>
    CoolingFailure = 3,
}
