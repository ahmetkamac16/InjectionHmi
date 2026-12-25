namespace InjectionHmi.Infrastructure.Simulation;

internal static class RandomExtensions
{
    /// <summary>
    /// Normal dağılımlı rastgele sayı (Box-Muller yöntemi). Proses gürültüsü için kullanılır.
    /// </summary>
    public static double NextGaussian(this Random random, double mean, double standardDeviation)
    {
        // 1 - NextDouble() sıfırı dışarıda bırakır; Log(0) tanımsızdır.
        double uniform1 = 1.0 - random.NextDouble();
        double uniform2 = random.NextDouble();
        double standardNormal = Math.Sqrt(-2.0 * Math.Log(uniform1)) * Math.Cos(2.0 * Math.PI * uniform2);

        return mean + (standardDeviation * standardNormal);
    }
}
