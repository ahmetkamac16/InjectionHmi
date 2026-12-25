using InjectionHmi.Core.Alarms;
using InjectionHmi.Core.Downtime;
using InjectionHmi.Core.Machines;
using InjectionHmi.Core.Production;
using InjectionHmi.Core.Shifts;
using InjectionHmi.Core.Tags;
using Microsoft.EntityFrameworkCore;

namespace InjectionHmi.Infrastructure.Persistence.Seed;

/// <summary>
/// Sentetik ana veri: Hat 1'deki makineler, tag'ler, alarm tanımları, vardiyalar, ürünler
/// ve duruş sebepleri.
/// Gerçek bir fabrikaya ait değildir. Kayıtlar önce domain factory'leriyle oluşturulur;
/// böylece domain kurallarına uymayan bir tanım (örn. operatör aksiyonu boş alarm)
/// migration oluşturulurken hata verir.
/// </summary>
internal static class MasterData
{
    private const string LineCode = "L1";
    private const int MachineCount = 4;
    private const double IdealCycleTimeSeconds = 28;

    private static readonly DateTime _seedTimestamp = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    // Her makinede bulunan tag'ler. Sıralama tag Id'lerini belirler; değiştirilmemelidir.
    private static readonly TagTemplate[] _machineTags =
    [
        new("CycleTime", TagDataType.Double, "s", "Çevrim süresi", 26, 28, 31, 0.2),
        new("Cushion", TagDataType.Double, "mm", "Malzeme yastığı", 3, 5, 8, 0.1),
        new("InjectionPressurePeak", TagDataType.Double, "bar", "Tepe enjeksiyon basıncı", 950, 1100, 1250, 10),
        new("MeltTemperature", TagDataType.Double, "°C", "Ergiyik sıcaklığı", 220, 230, 240, 0.5),
        new("MoldTemperature", TagDataType.Double, "°C", "Kalıp sıcaklığı", 55, 60, 65, 0.3),
        new("HydraulicOilTemp", TagDataType.Double, "°C", "Hidrolik yağ sıcaklığı", 35, 45, 55, 0.5),
        new("ClampForce", TagDataType.Double, "kN", "Kapama kuvveti", 760, 800, 840, 5),
        new("MachineState", TagDataType.Int32, "", "Makine durumu", null, null, null, 0),
        new("GoodCount", TagDataType.UInt32, "adet", "İyi parça sayacı", null, null, null, 0),
        new("ScrapCount", TagDataType.UInt32, "adet", "Hurda sayacı", null, null, null, 0),
    ];

    private static readonly TagTemplate _dryerDewPoint =
        new("DewPoint", TagDataType.Double, "°C", "Kurutucu çiğ noktası", null, -40, -30, 1);

    // Her makinede bulunan alarmlar.
    private static readonly AlarmTemplate[] _machineAlarms =
    [
        new(
            "CushionLow",
            "Cushion",
            AlarmCondition.BelowThreshold,
            Threshold: 3,
            Deadband: 0.5,
            DelaySeconds: 90,
            AlarmPriority.High,
            "Yastık düşük",
            "Çek valfi ve malzeme beslemesini kontrol et; son parçaları karantinaya al"),
        new(
            "MoldTemperatureDeviation",
            "MoldTemperature",
            AlarmCondition.DeviationFromTarget,
            Threshold: 5,
            Deadband: 1,
            DelaySeconds: 30,
            AlarmPriority.Medium,
            "Kalıp sıcaklığı sapması",
            "TCU su akışını ve hortumları kontrol et"),
        new(
            "HydraulicOilHigh",
            "HydraulicOilTemp",
            AlarmCondition.AboveThreshold,
            Threshold: 55,
            Deadband: 2,
            DelaySeconds: 30,
            AlarmPriority.High,
            "Hidrolik yağ sıcaklığı yüksek",
            "Soğutma suyunu kontrol et; bakımı çağır"),
        new(
            "CycleTimeDrift",
            "CycleTime",
            AlarmCondition.AboveThreshold,
            Threshold: 30.8,
            Deadband: 0.5,
            DelaySeconds: 150,
            AlarmPriority.Low,
            "Çevrim süresi kayması",
            "Kalıp açma ve robot zamanlamasını incele"),
    ];

    private static readonly AlarmTemplate _dryerDewPointHigh = new(
        "DewPointHigh",
        "DewPoint",
        AlarmCondition.AboveThreshold,
        Threshold: -20,
        Deadband: 2,
        DelaySeconds: 60,
        AlarmPriority.Medium,
        "Kurutucu çiğ noktası yüksek",
        "Kurutucuyu kontrol et; nemli malzemeyi besleme");

    private static int DryerDewPointTagId => (MachineCount * _machineTags.Length) + 1;

    public static void Apply(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<Machine>().HasData(CreateMachines());
        modelBuilder.Entity<Tag>().HasData(CreateTags());
        modelBuilder.Entity<AlarmDefinition>().HasData(CreateAlarmDefinitions());
        modelBuilder.Entity<Shift>().HasData(CreateShifts());
        modelBuilder.Entity<Product>().HasData(CreateProducts());
        modelBuilder.Entity<DowntimeReason>().HasData(CreateDowntimeReasons());
    }

    // Kurgu ürünler; hepsi tek gözlü kalıpla makinelerin ideal çevrim süresinde basılır.
    private static object[] CreateProducts()
    {
        Product[] products =
        [
            Product.Create("P-1001", "Kapak", "PP", IdealCycleTimeSeconds, cavityCount: 1),
            Product.Create("P-1002", "Bağlantı parçası", "ABS", IdealCycleTimeSeconds, cavityCount: 1),
            Product.Create("P-1003", "Muhafaza", "PC", IdealCycleTimeSeconds, cavityCount: 1),
        ];

        return products
            .Select((product, index) => (object)new
            {
                Id = index + 1,
                product.Code,
                product.Name,
                product.Material,
                product.IdealCycleTimeSeconds,
                product.CavityCount,
            })
            .ToArray();
    }

    // Duruş sebepleri. Planlı olanlar OEE'de planlı süreden düşülür.
    private static object[] CreateDowntimeReasons()
    {
        DowntimeReason[] reasons =
        [
            DowntimeReason.Create("Break", "Mola", DowntimeCategory.Planned),
            DowntimeReason.Create("PlannedMaintenance", "Planlı bakım", DowntimeCategory.Planned),
            DowntimeReason.Create("MoldChange", "Kalıp değişimi", DowntimeCategory.Planned),
            DowntimeReason.Create("MachineBreakdown", "Makine arızası", DowntimeCategory.Unplanned),
            DowntimeReason.Create("MoldBreakdown", "Kalıp arızası", DowntimeCategory.Unplanned),
            DowntimeReason.Create("MaterialShortage", "Malzeme bekleme", DowntimeCategory.Unplanned),
            DowntimeReason.Create("QualityHold", "Kalite onayı bekleme", DowntimeCategory.Unplanned),
            DowntimeReason.Create("NoOperator", "Operatör yok", DowntimeCategory.Unplanned),
        ];

        return reasons
            .Select((reason, index) => (object)new
            {
                Id = index + 1,
                reason.Code,
                reason.Name,
                reason.Category,
            })
            .ToArray();
    }

    // Üç vardiya düzeni (tesis yerel saati).
    private static object[] CreateShifts()
    {
        Shift[] shifts =
        [
            Shift.Create("V1", "1. Vardiya", new TimeOnly(0, 0), new TimeOnly(8, 0)),
            Shift.Create("V2", "2. Vardiya", new TimeOnly(8, 0), new TimeOnly(16, 0)),
            Shift.Create("V3", "3. Vardiya", new TimeOnly(16, 0), new TimeOnly(0, 0)),
        ];

        return shifts
            .Select((shift, index) => (object)new
            {
                Id = index + 1,
                shift.Code,
                shift.Name,
                shift.StartTime,
                shift.EndTime,
            })
            .ToArray();
    }

    private static object[] CreateMachines()
    {
        var rows = new List<object>();

        for (int machineNumber = 1; machineNumber <= MachineCount; machineNumber++)
        {
            Machine machine = Machine.Create(
                MachineCode(machineNumber),
                $"Enjeksiyon Makinesi {machineNumber}",
                LineCode,
                IdealCycleTimeSeconds,
                _seedTimestamp);

            rows.Add(new
            {
                Id = machineNumber,
                machine.Code,
                machine.Name,
                machine.LineCode,
                machine.IdealCycleTimeSeconds,
                machine.State,
                machine.StateChangedAt,
            });
        }

        return [.. rows];
    }

    private static object[] CreateTags()
    {
        var rows = new List<object>();

        for (int machineNumber = 1; machineNumber <= MachineCount; machineNumber++)
        {
            for (int index = 0; index < _machineTags.Length; index++)
            {
                TagTemplate template = _machineTags[index];
                string nodeId = $"ns=2;s={LineCode}.{MachineCode(machineNumber)}.{template.Name}";

                rows.Add(CreateTagRow(MachineTagId(machineNumber, index), machineNumber, nodeId, template));
            }
        }

        rows.Add(CreateTagRow(
            DryerDewPointTagId,
            machineId: null,
            $"ns=2;s={LineCode}.Dryer.{_dryerDewPoint.Name}",
            _dryerDewPoint));

        return [.. rows];
    }

    private static object[] CreateAlarmDefinitions()
    {
        var rows = new List<object>();
        int nextId = 1;

        for (int machineNumber = 1; machineNumber <= MachineCount; machineNumber++)
        {
            foreach (AlarmTemplate template in _machineAlarms)
            {
                int tagId = MachineTagId(machineNumber, IndexOfMachineTag(template.TagName));
                string code = $"{MachineCode(machineNumber)}.{template.CodeSuffix}";

                rows.Add(CreateAlarmRow(nextId++, code, tagId, template));
            }
        }

        rows.Add(CreateAlarmRow(
            nextId,
            $"{LineCode}.Dryer.{_dryerDewPointHigh.CodeSuffix}",
            DryerDewPointTagId,
            _dryerDewPointHigh));

        return [.. rows];
    }

    private static object CreateTagRow(int id, int? machineId, string nodeId, TagTemplate template)
    {
        Tag tag = Tag.Create(
            template.Name,
            nodeId,
            template.DataType,
            template.Unit,
            template.Description,
            machineId,
            template.Deadband);

        if (template.TargetValue is not null)
        {
            tag.SetLimits(new LimitRange(template.LowLimit, template.TargetValue.Value, template.HighLimit));
        }

        return new
        {
            Id = id,
            tag.MachineId,
            tag.Name,
            tag.NodeId,
            tag.DataType,
            tag.Unit,
            tag.Description,
            tag.TargetValue,
            tag.LowLimit,
            tag.HighLimit,
            tag.Deadband,
        };
    }

    private static object CreateAlarmRow(int id, string code, int tagId, AlarmTemplate template)
    {
        AlarmDefinition alarm = AlarmDefinition.Create(
            code,
            tagId,
            template.Condition,
            template.Threshold,
            template.Deadband,
            template.DelaySeconds,
            template.Priority,
            template.Message,
            template.OperatorAction);

        return new
        {
            Id = id,
            alarm.Code,
            alarm.TagId,
            alarm.Condition,
            alarm.Threshold,
            alarm.Deadband,
            alarm.DelaySeconds,
            alarm.Priority,
            alarm.Message,
            alarm.OperatorAction,
            alarm.IsEnabled,
        };
    }

    private static string MachineCode(int machineNumber) => $"IMM{machineNumber:00}";

    private static int MachineTagId(int machineNumber, int tagIndex) =>
        ((machineNumber - 1) * _machineTags.Length) + tagIndex + 1;

    private static int IndexOfMachineTag(string tagName)
    {
        int index = Array.FindIndex(_machineTags, template => template.Name == tagName);

        if (index < 0)
        {
            throw new InvalidOperationException($"Seed alarm refers to an unknown machine tag: '{tagName}'.");
        }

        return index;
    }

    private sealed record TagTemplate(
        string Name,
        TagDataType DataType,
        string Unit,
        string Description,
        double? LowLimit,
        double? TargetValue,
        double? HighLimit,
        double Deadband);

    private sealed record AlarmTemplate(
        string CodeSuffix,
        string TagName,
        AlarmCondition Condition,
        double Threshold,
        double Deadband,
        int DelaySeconds,
        AlarmPriority Priority,
        string Message,
        string OperatorAction);
}
