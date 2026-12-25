namespace InjectionHmi.Infrastructure.Simulation;

internal static class FirstOrderLag
{
    /// <summary>
    /// Değeri hedefe birinci dereceden gecikmeyle yaklaştırır. Sıcaklıklar gerçekte
    /// ani zıplamaz; zaman sabiti kadar sürede farkın yaklaşık %63'ü kapanır.
    /// </summary>
    public static double Approach(double current, double target, double elapsedSeconds, double timeConstantSeconds) =>
        target + ((current - target) * Math.Exp(-elapsedSeconds / timeConstantSeconds));
}
