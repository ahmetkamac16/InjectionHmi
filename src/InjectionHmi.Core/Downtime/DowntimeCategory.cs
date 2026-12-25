namespace InjectionHmi.Core.Downtime;

public enum DowntimeCategory
{
    /// <summary>Mola, planlı bakım gibi önceden planlanan duruşlar; OEE'de planlı süreden düşülür.</summary>
    Planned = 0,

    /// <summary>Arıza, malzeme bekleme gibi kayıplar; kullanılabilirliği düşürür.</summary>
    Unplanned = 1,
}
