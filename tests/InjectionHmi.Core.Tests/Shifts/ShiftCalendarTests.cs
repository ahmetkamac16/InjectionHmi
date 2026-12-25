using InjectionHmi.Core.Shifts;

namespace InjectionHmi.Core.Tests.Shifts;

public sealed class ShiftCalendarTests
{
    // Testler makinenin saat diliminden bağımsız olsun diye sabit UTC+3 kullanılır.
    private static readonly TimeZoneInfo _plantTimeZone =
        TimeZoneInfo.CreateCustomTimeZone("Plant", TimeSpan.FromHours(3), "Plant", "Plant");

    private static readonly Shift[] _shifts =
    [
        Shift.Create("V1", "1. Vardiya", new TimeOnly(0, 0), new TimeOnly(8, 0)),
        Shift.Create("V2", "2. Vardiya", new TimeOnly(8, 0), new TimeOnly(16, 0)),
        Shift.Create("V3", "3. Vardiya", new TimeOnly(16, 0), new TimeOnly(0, 0)),
    ];

    [Theory]
    [InlineData(0, 0, "V1")]
    [InlineData(7, 59, "V1")]
    [InlineData(8, 0, "V2")]
    [InlineData(10, 0, "V2")]
    [InlineData(15, 59, "V2")]
    [InlineData(16, 0, "V3")]
    [InlineData(23, 30, "V3")]
    public void GetShiftAt_ReturnsShiftCoveringLocalTime(int hour, int minute, string expectedCode)
    {
        var calendar = new ShiftCalendar(_shifts, _plantTimeZone);

        ShiftPeriod? period = calendar.GetShiftAt(Local(26, hour, minute));

        Assert.Equal(expectedCode, period?.Shift.Code);
    }

    [Fact]
    public void GetShiftAt_ShiftCrossingMidnight_EndsNextDay()
    {
        var calendar = new ShiftCalendar(_shifts, _plantTimeZone);

        ShiftPeriod period = calendar.GetShiftAt(Local(26, 20, 0))!;

        Assert.Equal(new DateTime(2026, 12, 26, 16, 0, 0), period.StartLocal);
        Assert.Equal(new DateTime(2026, 12, 27, 0, 0, 0), period.EndLocal);
        Assert.Equal(new DateTime(2026, 12, 26, 13, 0, 0, DateTimeKind.Utc), period.StartUtc);
        Assert.Equal(TimeSpan.FromHours(8), period.Shift.Duration);
    }

    [Fact]
    public void GetPrevious_FromSecondShift_ReturnsFirstShiftOfSameDay()
    {
        var calendar = new ShiftCalendar(_shifts, _plantTimeZone);
        ShiftPeriod current = calendar.GetShiftAt(Local(26, 10, 0))!;

        ShiftPeriod previous = calendar.GetPrevious(current)!;

        Assert.Equal("V1", previous.Shift.Code);
        Assert.Equal(new DateTime(2026, 12, 26, 0, 0, 0), previous.StartLocal);
    }

    [Fact]
    public void GetNext_FromThirdShift_ReturnsFirstShiftOfNextDay()
    {
        var calendar = new ShiftCalendar(_shifts, _plantTimeZone);
        ShiftPeriod current = calendar.GetShiftAt(Local(26, 20, 0))!;

        ShiftPeriod next = calendar.GetNext(current)!;

        Assert.Equal("V1", next.Shift.Code);
        Assert.Equal(new DateOnly(2026, 12, 27), next.ProductionDate);
    }

    [Fact]
    public void GetShiftAt_TimeNotCoveredByAnyShift_ReturnsNull()
    {
        var calendar = new ShiftCalendar([_shifts[0]], _plantTimeZone);

        Assert.Null(calendar.GetShiftAt(Local(26, 20, 0)));
    }

    // Tesis yerel saatini (UTC+3) UTC'ye çevirir.
    private static DateTime Local(int day, int hour, int minute) =>
        new DateTime(2026, 12, day, hour, minute, 0, DateTimeKind.Utc).AddHours(-3);
}
