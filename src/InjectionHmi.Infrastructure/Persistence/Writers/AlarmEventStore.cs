using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Common;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Writers;

internal sealed class AlarmEventStore(IDbContextFactory<HmiDbContext> contextFactory) : IAlarmEventStore
{
    public async Task<long> RaiseAsync(
        int alarmDefinitionId,
        double valueAtRaise,
        DateTime raisedAtUtc,
        CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        AlarmEvent alarm = AlarmEvent.Raise(alarmDefinitionId, valueAtRaise, raisedAtUtc);
        context.AlarmEvents.Add(alarm);
        await context.SaveChangesAsync(cancellationToken);

        return alarm.Id;
    }

    public Task<Result> AcknowledgeAsync(
        long alarmEventId,
        string acknowledgedBy,
        DateTime acknowledgedAtUtc,
        CancellationToken cancellationToken) =>
        UpdateAsync(alarmEventId, alarm => alarm.Acknowledge(acknowledgedBy, acknowledgedAtUtc), cancellationToken);

    public Task<Result> ClearAsync(long alarmEventId, DateTime clearedAtUtc, CancellationToken cancellationToken) =>
        UpdateAsync(alarmEventId, alarm => alarm.Clear(clearedAtUtc), cancellationToken);

    private async Task<Result> UpdateAsync(
        long alarmEventId,
        Func<AlarmEvent, Result> change,
        CancellationToken cancellationToken)
    {
        await using HmiDbContext context = await contextFactory.CreateDbContextAsync(cancellationToken);

        AlarmEvent? alarm = await context.AlarmEvents
            .SingleOrDefaultAsync(e => e.Id == alarmEventId, cancellationToken);

        if (alarm is null)
        {
            return Result.Failure(AlarmErrors.NotFound);
        }

        Result result = change(alarm);

        if (result.IsSuccess)
        {
            await context.SaveChangesAsync(cancellationToken);
        }

        return result;
    }
}
