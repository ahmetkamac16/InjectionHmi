using InjectionHmi.Core.Tags;

namespace InjectionHmi.Infrastructure.Simulation;

/// <summary>
/// Bir makinenin proses modeli ve modeldeki değerlerin yazılacağı tag Id'leri.
/// </summary>
internal sealed class SimulatedMachine(int machineId, MachineProcessModel model, IReadOnlyDictionary<string, int> tagIds)
{
    public int MachineId { get; } = machineId;

    public MachineProcessModel Model { get; } = model;

    public IReadOnlyList<TagSample> CreateSamples(DateTime timestampUtc)
    {
        DataQuality quality = Model.HasCommunicationLoss ? DataQuality.Bad : DataQuality.Good;

        return
        [
            Create(ProcessTagNames.CycleTime, Model.CycleTimeSeconds),
            Create(ProcessTagNames.Cushion, Model.CushionMm),
            Create(ProcessTagNames.InjectionPressurePeak, Model.InjectionPressurePeakBar),
            Create(ProcessTagNames.MeltTemperature, Model.MeltTemperature),
            Create(ProcessTagNames.MoldTemperature, Model.MoldTemperature),
            Create(ProcessTagNames.HydraulicOilTemp, Model.HydraulicOilTemperature),
            Create(ProcessTagNames.ClampForce, Model.ClampForceKn),
            Create(ProcessTagNames.MachineState, (int)Model.State),
            Create(ProcessTagNames.GoodCount, Model.GoodCount),
            Create(ProcessTagNames.ScrapCount, Model.ScrapCount),
        ];

        TagSample Create(string tagName, double value) =>
            new(tagIds[tagName], new TagValue(value, timestampUtc, quality));
    }
}
