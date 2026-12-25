using InjectionHmi.Core.Machines;

namespace InjectionHmi.Core.Kpi;

public static class RunTimeCalculator
{
    /// <summary>
    /// Makinenin verilen zaman aralığında "Çalışıyor" durumunda geçirdiği süre.
    /// Açık durum kaydı aralığın sonuna kadar sürmüş kabul edilir.
    /// </summary>
    public static TimeSpan GetRunTime(IEnumerable<MachineStateLog> logs, DateTime windowStartUtc, DateTime windowEndUtc)
    {
        ArgumentNullException.ThrowIfNull(logs);

        if (windowEndUtc <= windowStartUtc)
        {
            return TimeSpan.Zero;
        }

        long runTicks = 0;

        foreach (MachineStateLog log in logs.Where(log => log.State == MachineState.Running))
        {
            DateTime start = log.StartedAt > windowStartUtc ? log.StartedAt : windowStartUtc;
            DateTime logEnd = log.EndedAt ?? windowEndUtc;
            DateTime end = logEnd < windowEndUtc ? logEnd : windowEndUtc;

            if (end > start)
            {
                runTicks += (end - start).Ticks;
            }
        }

        return TimeSpan.FromTicks(runTicks);
    }
}
