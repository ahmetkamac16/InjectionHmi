using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Kpi;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Infrastructure.Configuration;
using InjectionHmi.Infrastructure.Kpi;
using InjectionHmi.Infrastructure.Persistence;
using InjectionHmi.Infrastructure.Tests.Support;

namespace InjectionHmi.Infrastructure.Tests.Kpi;

[Collection(DatabaseCollection.Name)]
public sealed class ShiftKpiReaderTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const int Precision = 6;
    private const double IdealCycleTimeSeconds = 28;

    // Tesis saati UTC+3: yerel 10:00 = 07:00 UTC; 2. vardiya yerel 08:00'de (05:00 UTC) başladı.
    private static readonly TimeZoneInfo _plantTimeZone =
        TimeZoneInfo.CreateCustomTimeZone("Plant", TimeSpan.FromHours(3), "Plant", "Plant");

    private static readonly DateTime _shiftStartUtc = new(2026, 12, 26, 5, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime _nowUtc = _shiftStartUtc.AddHours(2);

    public Task InitializeAsync() => fixture.ResetProcessDataAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetReportAsync_CurrentShift_CalculatesMachineAndLineOee()
    {
        await SeedImm01ProductionAsync(totalCycles: 200, scrapCycles: 4);
        ShiftKpiReader reader = CreateReader();

        ShiftKpiReport report = await reader.GetReportAsync(0, CancellationToken.None);

        OeeResult imm01 = report.FindMachine(SeedIds.Imm01)!;
        Assert.Equal("V2", report.Period.Shift.Code);
        Assert.Equal(TimeSpan.FromHours(2), imm01.PlannedTime);
        Assert.Equal(1.0, imm01.Availability, Precision);
        Assert.Equal(IdealCycleTimeSeconds * 200 / 7200, imm01.Performance, Precision);
        Assert.Equal(196.0 / 200, imm01.Quality, Precision);

        // Diğer 3 makine hiç çalışmadı: hat kullanılabilirliği 1/4.
        Assert.Equal(0.25, report.Line.Availability, Precision);
        Assert.Equal(200, report.Line.TotalCount);
    }

    [Fact]
    public async Task GetReportAsync_PreviousShift_ReturnsFirstShift()
    {
        ShiftKpiReader reader = CreateReader();

        ShiftKpiReport report = await reader.GetReportAsync(-1, CancellationToken.None);

        Assert.Equal("V1", report.Period.Shift.Code);
        Assert.Equal(0, report.Line.TotalCount);
    }

    [Fact]
    public async Task GetReportAsync_PlannedDowntime_IsSubtractedFromPlannedTime()
    {
        await using (HmiDbContext context = fixture.ContextFactory.CreateDbContext())
        {
            // 1 saat çalıştı, 30 dk mola, 30 dk arıza.
            MachineStateLog running = MachineStateLog.Start(SeedIds.Imm01, MachineState.Running, _shiftStartUtc);
            running.Close(_shiftStartUtc.AddHours(1));
            context.MachineStateLogs.Add(running);
            context.MachineStateLogs.Add(MachineStateLog.Start(SeedIds.Imm01, MachineState.Idle, _shiftStartUtc.AddHours(1)));

            DowntimeEvent breakTime = DowntimeEvent.Start(SeedIds.Imm01, _shiftStartUtc.AddHours(1));
            breakTime.End(_shiftStartUtc.AddMinutes(90));
            breakTime.AssignReason(SeedIds.BreakReason, "Operator01", _shiftStartUtc.AddHours(1));

            DowntimeEvent breakdown = DowntimeEvent.Start(SeedIds.Imm01, _shiftStartUtc.AddMinutes(90));
            breakdown.AssignReason(SeedIds.MachineBreakdownReason, "Operator01", _shiftStartUtc.AddMinutes(90));

            context.DowntimeEvents.AddRange(breakTime, breakdown);
            await context.SaveChangesAsync();
        }

        ShiftKpiReport report = await CreateReader().GetReportAsync(0, CancellationToken.None);

        OeeResult imm01 = report.FindMachine(SeedIds.Imm01)!;
        Assert.Equal(TimeSpan.FromMinutes(90), imm01.PlannedTime);
        Assert.Equal(60.0 / 90, imm01.Availability, Precision);
    }

    [Fact]
    public async Task GetReportAsync_ManualScrap_LowersQualityButNotTotal()
    {
        await SeedImm01ProductionAsync(totalCycles: 100, scrapCycles: 0);

        await using (HmiDbContext context = fixture.ContextFactory.CreateDbContext())
        {
            context.ManualScrapEntries.Add(
                ManualScrapEntry.Create(SeedIds.Imm01, null, ScrapReason.Flash, 5, "Operator01", _shiftStartUtc.AddMinutes(30)));
            await context.SaveChangesAsync();
        }

        ShiftKpiReport report = await CreateReader().GetReportAsync(0, CancellationToken.None);

        OeeResult imm01 = report.FindMachine(SeedIds.Imm01)!;
        Assert.Equal(100, imm01.TotalCount);
        Assert.Equal(5, imm01.ScrapCount);
        Assert.Equal(0.95, imm01.Quality, Precision);
    }

    private ShiftKpiReader CreateReader() =>
        new(fixture.ContextFactory, new FixedClock(_nowUtc), new PlantOptions(_plantTimeZone));

    private async Task SeedImm01ProductionAsync(int totalCycles, int scrapCycles)
    {
        await using HmiDbContext context = fixture.ContextFactory.CreateDbContext();

        context.MachineStateLogs.Add(MachineStateLog.Start(SeedIds.Imm01, MachineState.Running, _shiftStartUtc));

        for (int index = 0; index < totalCycles; index++)
        {
            DateTime cycleEnd = _shiftStartUtc.AddSeconds((index + 1) * 30);
            context.ProductionCycles.Add(index < scrapCycles
                ? ProductionCycle.CreateScrap(SeedIds.Imm01, cycleEnd, 30, ScrapReason.ShortShot)
                : ProductionCycle.CreateGood(SeedIds.Imm01, cycleEnd, 30));
        }

        // Vardiyadan önceki çevrim sayılmamalı.
        context.ProductionCycles.Add(ProductionCycle.CreateGood(SeedIds.Imm01, _shiftStartUtc.AddMinutes(-1), 30));

        await context.SaveChangesAsync();
    }
}
