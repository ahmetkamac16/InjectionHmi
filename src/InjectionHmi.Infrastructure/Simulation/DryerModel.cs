namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Merkezi kurutucu. Çiğ noktası yükselirse (nemli malzeme) tüm makinelerde
/// gümüş çizgi (splay) hurdası artar.
/// </summary>
internal sealed class DryerModel(Random random)
{
    private const double NominalDewPoint = -40;
    private const double FaultyDewPoint = -10;
    private const double TimeConstantSeconds = 300;
    private const double DewPointNoise = 0.3;

    private double _trueDewPoint = NominalDewPoint;

    public bool IsFaulty { get; set; }

    public double DewPoint { get; private set; } = NominalDewPoint;

    public void Advance(double elapsedSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedSeconds);

        double target = IsFaulty ? FaultyDewPoint : NominalDewPoint;
        _trueDewPoint = FirstOrderLag.Approach(_trueDewPoint, target, elapsedSeconds, TimeConstantSeconds);
        DewPoint = _trueDewPoint + random.NextGaussian(0, DewPointNoise);
    }
}
