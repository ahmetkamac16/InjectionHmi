namespace InjectionHmi.Core.Shifts;

/// <summary>
/// Vardiya tanımlarını tesisin saat dilimine göre gerçek zaman aralıklarına çevirir.
/// </summary>
public sealed class ShiftCalendar
{
    private readonly IReadOnlyList<Shift> _shifts;
    private readonly TimeZoneInfo _plantTimeZone;

    public ShiftCalendar(IEnumerable<Shift> shifts, TimeZoneInfo plantTimeZone)
    {
        ArgumentNullException.ThrowIfNull(shifts);
        ArgumentNullException.ThrowIfNull(plantTimeZone);

        _shifts = shifts.ToArray();
        _plantTimeZone = plantTimeZone;

        if (_shifts.Count == 0)
        {
            throw new ArgumentException("At least one shift is required.", nameof(shifts));
        }
    }

    /// <returns>Verilen anı kapsayan vardiya; vardiyalar arasında boşluk varsa null.</returns>
    public ShiftPeriod? GetShiftAt(DateTime utc)
    {
        DateTime local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), _plantTimeZone);
        DateOnly today = DateOnly.FromDateTime(local);

        // Gece yarısını geçen vardiya bir önceki günde başlamış olabilir.
        foreach (DateOnly productionDate in new[] { today.AddDays(-1), today })
        {
            foreach (Shift shift in _shifts)
            {
                ShiftPeriod period = CreatePeriod(shift, productionDate);

                if (period.Contains(utc))
                {
                    return period;
                }
            }
        }

        return null;
    }

    public ShiftPeriod? GetPrevious(ShiftPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);
        return GetShiftAt(period.StartUtc.AddTicks(-1));
    }

    public ShiftPeriod? GetNext(ShiftPeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);
        return GetShiftAt(period.EndUtc);
    }

    private ShiftPeriod CreatePeriod(Shift shift, DateOnly productionDate)
    {
        DateTime startLocal = productionDate.ToDateTime(shift.StartTime);
        DateTime endLocal = productionDate.ToDateTime(shift.EndTime);

        if (shift.CrossesMidnight)
        {
            endLocal = endLocal.AddDays(1);
        }

        return new ShiftPeriod(
            shift,
            productionDate,
            TimeZoneInfo.ConvertTimeToUtc(startLocal, _plantTimeZone),
            TimeZoneInfo.ConvertTimeToUtc(endLocal, _plantTimeZone),
            startLocal,
            endLocal);
    }
}
