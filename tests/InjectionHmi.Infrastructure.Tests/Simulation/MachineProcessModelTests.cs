using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Simulation;
using InjectionHmi.Infrastructure.Simulation;

namespace InjectionHmi.Infrastructure.Tests.Simulation;

/// <summary>
/// Proses modelinin davranışı. Veritabanı gerektirmez; sabit tohum sayesinde sonuçlar tekrarlanabilir.
/// </summary>
public sealed class MachineProcessModelTests
{
    private const double IdealCycleTimeSeconds = 28;
    private const double NormalDewPoint = -40;
    private const int OneHourSeconds = 3600;

    [Fact]
    public void Advance_NotRunning_ProducesNoCycles()
    {
        MachineProcessModel model = CreateModel();

        IReadOnlyList<CompletedCycle> cycles = model.Advance(OneHourSeconds, NormalDewPoint);

        Assert.Empty(cycles);
    }

    [Fact]
    public void Advance_RunningOneHourWithoutFaults_ProducesExpectedCyclesWithLowScrap()
    {
        MachineProcessModel model = CreateRunningModel();

        List<CompletedCycle> cycles = RunSeconds(model, OneHourSeconds);

        // ~3600 / 28,3 s ≈ 127 çevrim
        Assert.InRange(cycles.Count, 115, 135);
        Assert.True(cycles.Count(cycle => cycle.IsScrap) < cycles.Count * 0.05);
        Assert.Equal(cycles.Count, model.GoodCount + model.ScrapCount);
    }

    [Fact]
    public void CheckValveWear_LowersCushionAndCausesShortShots()
    {
        MachineProcessModel model = CreateRunningModel();
        model.SetFault(MachineFault.CheckValveWear);

        List<CompletedCycle> cycles = RunSeconds(model, OneHourSeconds);

        Assert.True(model.CushionMm < 3);
        Assert.Contains(cycles, cycle => cycle.ScrapReason == ScrapReason.ShortShot);
    }

    [Fact]
    public void ClearingCheckValveWear_RestoresCushion()
    {
        MachineProcessModel model = CreateRunningModel();
        model.SetFault(MachineFault.CheckValveWear);
        RunSeconds(model, OneHourSeconds);

        model.SetFault(MachineFault.None);
        RunSeconds(model, 120);

        Assert.InRange(model.CushionMm, 4, 6);
    }

    [Fact]
    public void MoldTemperatureControllerFailure_RaisesMoldTemperatureAboveLimit()
    {
        MachineProcessModel model = CreateRunningModel();
        model.SetFault(MachineFault.MoldTemperatureControllerFailure);

        RunSeconds(model, 600);

        Assert.True(model.MoldTemperature > 65);
    }

    [Fact]
    public void CoolingFailure_HeatsOilAndSlowsCycles()
    {
        MachineProcessModel model = CreateRunningModel();
        model.SetFault(MachineFault.CoolingFailure);

        List<CompletedCycle> cycles = RunSeconds(model, OneHourSeconds);

        Assert.True(model.HydraulicOilTemperature > 55);
        Assert.True(cycles[^1].CycleTimeSeconds > 30.8);
    }

    [Fact]
    public void WetMaterial_CausesSplay()
    {
        MachineProcessModel model = CreateRunningModel();
        var cycles = new List<CompletedCycle>();

        for (int second = 0; second < OneHourSeconds; second++)
        {
            cycles.AddRange(model.Advance(1, dryerDewPoint: -10));
        }

        Assert.Contains(cycles, cycle => cycle.ScrapReason == ScrapReason.Splay);
    }

    private static MachineProcessModel CreateModel() =>
        new(IdealCycleTimeSeconds, new Random(42), goodCount: 0, scrapCount: 0);

    private static MachineProcessModel CreateRunningModel()
    {
        MachineProcessModel model = CreateModel();
        model.SetState(MachineState.Running);
        return model;
    }

    private static List<CompletedCycle> RunSeconds(MachineProcessModel model, int seconds)
    {
        var cycles = new List<CompletedCycle>();

        for (int second = 0; second < seconds; second++)
        {
            cycles.AddRange(model.Advance(1, NormalDewPoint));
        }

        return cycles;
    }
}
