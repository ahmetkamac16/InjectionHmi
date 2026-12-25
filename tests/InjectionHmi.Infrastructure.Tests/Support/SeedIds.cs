namespace InjectionHmi.Infrastructure.Tests.Support;

/// <summary>
/// Ana veri migration'ındaki sabit Id'ler (bkz. Persistence/Seed/MasterData.cs).
/// </summary>
internal static class SeedIds
{
    public const int MachineCount = 4;
    public const int TagCount = 41;
    public const int AlarmDefinitionCount = 17;
    public const int ProductCount = 3;
    public const int DowntimeReasonCount = 8;

    public const int Imm01 = 1;
    public const int Imm01CycleTime = 1;
    public const int Imm01Cushion = 2;
    public const int Imm01MoldTemperature = 5;
    public const int Imm01CushionLowAlarm = 1;

    public const int Product1001 = 1;
    public const int Product1002 = 2;

    public const int BreakReason = 1;
    public const int MachineBreakdownReason = 4;
}
