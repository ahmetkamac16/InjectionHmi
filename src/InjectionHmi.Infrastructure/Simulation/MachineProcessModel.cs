using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Simulation;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Bir enjeksiyon makinesinin basitleştirilmiş proses modeli. Sıcaklıklar zamanla, yastık,
/// basınç ve kapama kuvveti her çevrimde değişir. Arızalar değerleri yavaşça kaydırır;
/// değerler sınır dışına çıktıkça çevrimin hurda olma olasılığı artar.
/// Nominal değerler ana verideki hedeflerle uyumludur.
/// </summary>
internal sealed class MachineProcessModel
{
    private const double NominalCushionMm = 5;
    private const double NominalInjectionPressureBar = 1100;
    private const double NominalMeltTemperature = 230;
    private const double NominalMoldTemperature = 60;
    private const double NominalOilTemperature = 45;
    private const double NominalClampForceKn = 800;

    private const double MeltTimeConstantSeconds = 120;
    private const double MoldTimeConstantSeconds = 90;
    private const double OilTimeConstantSeconds = 300;
    private const double TemperatureNoise = 0.15;

    private const double CycleTimeBiasSeconds = 0.3;
    private const double CycleTimeNoiseSeconds = 0.2;
    private const double SlowCycleOilThreshold = 50;
    private const double SlowCycleSecondsPerOilDegree = 0.3;
    private const double MinimumCycleTimeRatio = 0.9;

    private const double CushionNoiseMm = 0.15;
    private const double PressureNoiseBar = 12;
    private const double PressurePerColdMeltDegreeBar = 6;
    private const double PressurePerWearMmBar = 25;
    private const double ClampForceNoiseKn = 3;

    // Arızalar
    private const double CheckValveWearPerCycleMm = 0.08;
    private const double MoldDriftPerSecond = 0.03;
    private const double MoldRecoveryPerSecond = 0.1;
    private const double MaxMoldDrift = 12;
    private const double FaultyOilTarget = 62;

    // Hurda: eşikler ana verideki sınırlarla uyumludur.
    private const double ShortShotCushionMm = 3;
    private const double ShortShotProbability = 0.6;
    private const double FlashPressureBar = 1250;
    private const double FlashProbability = 0.3;
    private const double SinkMarkMoldDeviation = 5;
    private const double SinkMarkProbability = 0.3;
    private const double SplayDewPoint = -20;
    private const double SplayProbability = 0.4;
    private const double BaseScrapProbability = 0.01;

    // İletişim kopması (kalite: Bad)
    private const double CommunicationLossProbabilityPerSecond = 0.0005;
    private const double CommunicationLossDurationSeconds = 8;

    private readonly Random _random;
    private readonly double _idealCycleTimeSeconds;

    private double _trueMeltTemperature = NominalMeltTemperature;
    private double _trueMoldTemperature = NominalMoldTemperature;
    private double _trueOilTemperature = NominalOilTemperature;
    private double _checkValveWearMm;
    private double _moldDrift;
    private double _cycleElapsedSeconds;
    private double _currentCycleDurationSeconds;
    private double _communicationLossRemainingSeconds;

    public MachineProcessModel(double idealCycleTimeSeconds, Random random, long goodCount, long scrapCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(idealCycleTimeSeconds);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfNegative(goodCount);
        ArgumentOutOfRangeException.ThrowIfNegative(scrapCount);

        _idealCycleTimeSeconds = idealCycleTimeSeconds;
        _random = random;
        GoodCount = goodCount;
        ScrapCount = scrapCount;

        CycleTimeSeconds = idealCycleTimeSeconds;
        CushionMm = NominalCushionMm;
        InjectionPressurePeakBar = NominalInjectionPressureBar;
        MeltTemperature = NominalMeltTemperature;
        MoldTemperature = NominalMoldTemperature;
        HydraulicOilTemperature = NominalOilTemperature;
        ClampForceKn = NominalClampForceKn;

        _currentCycleDurationSeconds = NextCycleDuration();
    }

    public MachineState State { get; private set; } = MachineState.Unknown;

    public MachineFault Fault { get; private set; } = MachineFault.None;

    public double CycleTimeSeconds { get; private set; }

    public double CushionMm { get; private set; }

    public double InjectionPressurePeakBar { get; private set; }

    public double MeltTemperature { get; private set; }

    public double MoldTemperature { get; private set; }

    public double HydraulicOilTemperature { get; private set; }

    public double ClampForceKn { get; private set; }

    public long GoodCount { get; private set; }

    public long ScrapCount { get; private set; }

    public bool HasCommunicationLoss => _communicationLossRemainingSeconds > 0;

    public void SetState(MachineState state)
    {
        if (state == State)
        {
            return;
        }

        State = state;

        if (state != MachineState.Running)
        {
            // Duran makinede yarım kalan çevrim sayılmaz.
            _cycleElapsedSeconds = 0;
        }
    }

    public void SetFault(MachineFault fault)
    {
        if (fault == Fault)
        {
            return;
        }

        Fault = fault;

        if (fault != MachineFault.CheckValveWear)
        {
            // Arıza giderildi: çek valf değiştirilmiş kabul edilir.
            _checkValveWearMm = 0;
        }
    }

    /// <summary>
    /// Modeli verilen (simülasyon) süresi kadar ilerletir.
    /// </summary>
    /// <returns>Bu sürede tamamlanan çevrimler.</returns>
    public IReadOnlyList<CompletedCycle> Advance(double elapsedSeconds, double dryerDewPoint)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedSeconds);

        UpdateMoldDrift(elapsedSeconds);
        UpdateTemperatures(elapsedSeconds);
        UpdateCommunication(elapsedSeconds);

        if (State != MachineState.Running)
        {
            return [];
        }

        var completedCycles = new List<CompletedCycle>();
        _cycleElapsedSeconds += elapsedSeconds;

        while (_cycleElapsedSeconds >= _currentCycleDurationSeconds)
        {
            _cycleElapsedSeconds -= _currentCycleDurationSeconds;
            completedCycles.Add(CompleteCycle(dryerDewPoint));
            _currentCycleDurationSeconds = NextCycleDuration();
        }

        return completedCycles;
    }

    private void UpdateMoldDrift(double elapsedSeconds)
    {
        _moldDrift = Fault == MachineFault.MoldTemperatureControllerFailure
            ? Math.Min(MaxMoldDrift, _moldDrift + (MoldDriftPerSecond * elapsedSeconds))
            : Math.Max(0, _moldDrift - (MoldRecoveryPerSecond * elapsedSeconds));
    }

    private void UpdateTemperatures(double elapsedSeconds)
    {
        double oilTarget = Fault == MachineFault.CoolingFailure ? FaultyOilTarget : NominalOilTemperature;

        _trueMeltTemperature = FirstOrderLag.Approach(
            _trueMeltTemperature,
            NominalMeltTemperature,
            elapsedSeconds,
            MeltTimeConstantSeconds);

        _trueMoldTemperature = FirstOrderLag.Approach(
            _trueMoldTemperature,
            NominalMoldTemperature + _moldDrift,
            elapsedSeconds,
            MoldTimeConstantSeconds);

        _trueOilTemperature = FirstOrderLag.Approach(
            _trueOilTemperature,
            oilTarget,
            elapsedSeconds,
            OilTimeConstantSeconds);

        // Ölçülen değer = gerçek değer + ölçüm gürültüsü
        MeltTemperature = _trueMeltTemperature + _random.NextGaussian(0, TemperatureNoise);
        MoldTemperature = _trueMoldTemperature + _random.NextGaussian(0, TemperatureNoise);
        HydraulicOilTemperature = _trueOilTemperature + _random.NextGaussian(0, TemperatureNoise);
    }

    private void UpdateCommunication(double elapsedSeconds)
    {
        if (_communicationLossRemainingSeconds > 0)
        {
            _communicationLossRemainingSeconds = Math.Max(0, _communicationLossRemainingSeconds - elapsedSeconds);
            return;
        }

        if (_random.NextDouble() < CommunicationLossProbabilityPerSecond * elapsedSeconds)
        {
            _communicationLossRemainingSeconds = CommunicationLossDurationSeconds;
        }
    }

    private CompletedCycle CompleteCycle(double dryerDewPoint)
    {
        if (Fault == MachineFault.CheckValveWear)
        {
            _checkValveWearMm += CheckValveWearPerCycleMm;
        }

        CycleTimeSeconds = _currentCycleDurationSeconds;

        CushionMm = Math.Max(0, NominalCushionMm - _checkValveWearMm + _random.NextGaussian(0, CushionNoiseMm));

        // Soğuk ergiyik ve aşınmış çek valf daha yüksek basınç gerektirir.
        InjectionPressurePeakBar = NominalInjectionPressureBar
            + ((NominalMeltTemperature - _trueMeltTemperature) * PressurePerColdMeltDegreeBar)
            + (_checkValveWearMm * PressurePerWearMmBar)
            + _random.NextGaussian(0, PressureNoiseBar);

        ClampForceKn = NominalClampForceKn + _random.NextGaussian(0, ClampForceNoiseKn);

        ScrapReason scrapReason = DetermineScrapReason(dryerDewPoint);

        if (scrapReason == ScrapReason.None)
        {
            GoodCount++;
        }
        else
        {
            ScrapCount++;
        }

        return new CompletedCycle(CycleTimeSeconds, scrapReason);
    }

    private ScrapReason DetermineScrapReason(double dryerDewPoint)
    {
        if (CushionMm < ShortShotCushionMm && _random.NextDouble() < ShortShotProbability)
        {
            return ScrapReason.ShortShot;
        }

        if (InjectionPressurePeakBar > FlashPressureBar && _random.NextDouble() < FlashProbability)
        {
            return ScrapReason.Flash;
        }

        if (Math.Abs(MoldTemperature - NominalMoldTemperature) > SinkMarkMoldDeviation
            && _random.NextDouble() < SinkMarkProbability)
        {
            return ScrapReason.SinkMark;
        }

        if (dryerDewPoint > SplayDewPoint && _random.NextDouble() < SplayProbability)
        {
            return ScrapReason.Splay;
        }

        if (_random.NextDouble() < BaseScrapProbability)
        {
            return ScrapReason.Other;
        }

        return ScrapReason.None;
    }

    private double NextCycleDuration()
    {
        // Sıcak yağ hidrolik hareketleri yavaşlatır, çevrim uzar.
        double oilPenaltySeconds = Math.Max(0, _trueOilTemperature - SlowCycleOilThreshold)
            * SlowCycleSecondsPerOilDegree;

        double duration = _idealCycleTimeSeconds
            + CycleTimeBiasSeconds
            + oilPenaltySeconds
            + _random.NextGaussian(0, CycleTimeNoiseSeconds);

        return Math.Max(_idealCycleTimeSeconds * MinimumCycleTimeRatio, duration);
    }
}
