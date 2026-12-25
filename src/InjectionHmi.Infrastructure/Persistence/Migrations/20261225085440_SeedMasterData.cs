using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace InjectionHmi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedMasterData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Machines",
                columns: new[] { "Id", "Code", "IdealCycleTimeSeconds", "LineCode", "Name", "State", "StateChangedAt" },
                values: new object[,]
                {
                    { 1, "IMM01", 28.0, "L1", "Enjeksiyon Makinesi 1", "Unknown", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 2, "IMM02", 28.0, "L1", "Enjeksiyon Makinesi 2", "Unknown", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 3, "IMM03", 28.0, "L1", "Enjeksiyon Makinesi 3", "Unknown", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) },
                    { 4, "IMM04", 28.0, "L1", "Enjeksiyon Makinesi 4", "Unknown", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) }
                });

            migrationBuilder.InsertData(
                table: "Tags",
                columns: new[] { "Id", "DataType", "Deadband", "Description", "HighLimit", "LowLimit", "MachineId", "Name", "NodeId", "TargetValue", "Unit" },
                values: new object[] { 41, "Double", 1.0, "Kurutucu çiğ noktası", -30.0, null, null, "DewPoint", "ns=2;s=L1.Dryer.DewPoint", -40.0, "°C" });

            migrationBuilder.InsertData(
                table: "AlarmDefinitions",
                columns: new[] { "Id", "Code", "Condition", "Deadband", "DelaySeconds", "IsEnabled", "Message", "OperatorAction", "Priority", "TagId", "Threshold" },
                values: new object[] { 17, "L1.Dryer.DewPointHigh", "AboveThreshold", 2.0, 60, true, "Kurutucu çiğ noktası yüksek", "Kurutucuyu kontrol et; nemli malzemeyi besleme", "Medium", 41, -20.0 });

            migrationBuilder.InsertData(
                table: "Tags",
                columns: new[] { "Id", "DataType", "Deadband", "Description", "HighLimit", "LowLimit", "MachineId", "Name", "NodeId", "TargetValue", "Unit" },
                values: new object[,]
                {
                    { 1, "Double", 0.20000000000000001, "Çevrim süresi", 31.0, 26.0, 1, "CycleTime", "ns=2;s=L1.IMM01.CycleTime", 28.0, "s" },
                    { 2, "Double", 0.10000000000000001, "Malzeme yastığı", 8.0, 3.0, 1, "Cushion", "ns=2;s=L1.IMM01.Cushion", 5.0, "mm" },
                    { 3, "Double", 10.0, "Tepe enjeksiyon basıncı", 1250.0, 950.0, 1, "InjectionPressurePeak", "ns=2;s=L1.IMM01.InjectionPressurePeak", 1100.0, "bar" },
                    { 4, "Double", 0.5, "Ergiyik sıcaklığı", 240.0, 220.0, 1, "MeltTemperature", "ns=2;s=L1.IMM01.MeltTemperature", 230.0, "°C" },
                    { 5, "Double", 0.29999999999999999, "Kalıp sıcaklığı", 65.0, 55.0, 1, "MoldTemperature", "ns=2;s=L1.IMM01.MoldTemperature", 60.0, "°C" },
                    { 6, "Double", 0.5, "Hidrolik yağ sıcaklığı", 55.0, 35.0, 1, "HydraulicOilTemp", "ns=2;s=L1.IMM01.HydraulicOilTemp", 45.0, "°C" },
                    { 7, "Double", 5.0, "Kapama kuvveti", 840.0, 760.0, 1, "ClampForce", "ns=2;s=L1.IMM01.ClampForce", 800.0, "kN" },
                    { 8, "Int32", 0.0, "Makine durumu", null, null, 1, "MachineState", "ns=2;s=L1.IMM01.MachineState", null, "" },
                    { 9, "UInt32", 0.0, "İyi parça sayacı", null, null, 1, "GoodCount", "ns=2;s=L1.IMM01.GoodCount", null, "adet" },
                    { 10, "UInt32", 0.0, "Hurda sayacı", null, null, 1, "ScrapCount", "ns=2;s=L1.IMM01.ScrapCount", null, "adet" },
                    { 11, "Double", 0.20000000000000001, "Çevrim süresi", 31.0, 26.0, 2, "CycleTime", "ns=2;s=L1.IMM02.CycleTime", 28.0, "s" },
                    { 12, "Double", 0.10000000000000001, "Malzeme yastığı", 8.0, 3.0, 2, "Cushion", "ns=2;s=L1.IMM02.Cushion", 5.0, "mm" },
                    { 13, "Double", 10.0, "Tepe enjeksiyon basıncı", 1250.0, 950.0, 2, "InjectionPressurePeak", "ns=2;s=L1.IMM02.InjectionPressurePeak", 1100.0, "bar" },
                    { 14, "Double", 0.5, "Ergiyik sıcaklığı", 240.0, 220.0, 2, "MeltTemperature", "ns=2;s=L1.IMM02.MeltTemperature", 230.0, "°C" },
                    { 15, "Double", 0.29999999999999999, "Kalıp sıcaklığı", 65.0, 55.0, 2, "MoldTemperature", "ns=2;s=L1.IMM02.MoldTemperature", 60.0, "°C" },
                    { 16, "Double", 0.5, "Hidrolik yağ sıcaklığı", 55.0, 35.0, 2, "HydraulicOilTemp", "ns=2;s=L1.IMM02.HydraulicOilTemp", 45.0, "°C" },
                    { 17, "Double", 5.0, "Kapama kuvveti", 840.0, 760.0, 2, "ClampForce", "ns=2;s=L1.IMM02.ClampForce", 800.0, "kN" },
                    { 18, "Int32", 0.0, "Makine durumu", null, null, 2, "MachineState", "ns=2;s=L1.IMM02.MachineState", null, "" },
                    { 19, "UInt32", 0.0, "İyi parça sayacı", null, null, 2, "GoodCount", "ns=2;s=L1.IMM02.GoodCount", null, "adet" },
                    { 20, "UInt32", 0.0, "Hurda sayacı", null, null, 2, "ScrapCount", "ns=2;s=L1.IMM02.ScrapCount", null, "adet" },
                    { 21, "Double", 0.20000000000000001, "Çevrim süresi", 31.0, 26.0, 3, "CycleTime", "ns=2;s=L1.IMM03.CycleTime", 28.0, "s" },
                    { 22, "Double", 0.10000000000000001, "Malzeme yastığı", 8.0, 3.0, 3, "Cushion", "ns=2;s=L1.IMM03.Cushion", 5.0, "mm" },
                    { 23, "Double", 10.0, "Tepe enjeksiyon basıncı", 1250.0, 950.0, 3, "InjectionPressurePeak", "ns=2;s=L1.IMM03.InjectionPressurePeak", 1100.0, "bar" },
                    { 24, "Double", 0.5, "Ergiyik sıcaklığı", 240.0, 220.0, 3, "MeltTemperature", "ns=2;s=L1.IMM03.MeltTemperature", 230.0, "°C" },
                    { 25, "Double", 0.29999999999999999, "Kalıp sıcaklığı", 65.0, 55.0, 3, "MoldTemperature", "ns=2;s=L1.IMM03.MoldTemperature", 60.0, "°C" },
                    { 26, "Double", 0.5, "Hidrolik yağ sıcaklığı", 55.0, 35.0, 3, "HydraulicOilTemp", "ns=2;s=L1.IMM03.HydraulicOilTemp", 45.0, "°C" },
                    { 27, "Double", 5.0, "Kapama kuvveti", 840.0, 760.0, 3, "ClampForce", "ns=2;s=L1.IMM03.ClampForce", 800.0, "kN" },
                    { 28, "Int32", 0.0, "Makine durumu", null, null, 3, "MachineState", "ns=2;s=L1.IMM03.MachineState", null, "" },
                    { 29, "UInt32", 0.0, "İyi parça sayacı", null, null, 3, "GoodCount", "ns=2;s=L1.IMM03.GoodCount", null, "adet" },
                    { 30, "UInt32", 0.0, "Hurda sayacı", null, null, 3, "ScrapCount", "ns=2;s=L1.IMM03.ScrapCount", null, "adet" },
                    { 31, "Double", 0.20000000000000001, "Çevrim süresi", 31.0, 26.0, 4, "CycleTime", "ns=2;s=L1.IMM04.CycleTime", 28.0, "s" },
                    { 32, "Double", 0.10000000000000001, "Malzeme yastığı", 8.0, 3.0, 4, "Cushion", "ns=2;s=L1.IMM04.Cushion", 5.0, "mm" },
                    { 33, "Double", 10.0, "Tepe enjeksiyon basıncı", 1250.0, 950.0, 4, "InjectionPressurePeak", "ns=2;s=L1.IMM04.InjectionPressurePeak", 1100.0, "bar" },
                    { 34, "Double", 0.5, "Ergiyik sıcaklığı", 240.0, 220.0, 4, "MeltTemperature", "ns=2;s=L1.IMM04.MeltTemperature", 230.0, "°C" },
                    { 35, "Double", 0.29999999999999999, "Kalıp sıcaklığı", 65.0, 55.0, 4, "MoldTemperature", "ns=2;s=L1.IMM04.MoldTemperature", 60.0, "°C" },
                    { 36, "Double", 0.5, "Hidrolik yağ sıcaklığı", 55.0, 35.0, 4, "HydraulicOilTemp", "ns=2;s=L1.IMM04.HydraulicOilTemp", 45.0, "°C" },
                    { 37, "Double", 5.0, "Kapama kuvveti", 840.0, 760.0, 4, "ClampForce", "ns=2;s=L1.IMM04.ClampForce", 800.0, "kN" },
                    { 38, "Int32", 0.0, "Makine durumu", null, null, 4, "MachineState", "ns=2;s=L1.IMM04.MachineState", null, "" },
                    { 39, "UInt32", 0.0, "İyi parça sayacı", null, null, 4, "GoodCount", "ns=2;s=L1.IMM04.GoodCount", null, "adet" },
                    { 40, "UInt32", 0.0, "Hurda sayacı", null, null, 4, "ScrapCount", "ns=2;s=L1.IMM04.ScrapCount", null, "adet" }
                });

            migrationBuilder.InsertData(
                table: "AlarmDefinitions",
                columns: new[] { "Id", "Code", "Condition", "Deadband", "DelaySeconds", "IsEnabled", "Message", "OperatorAction", "Priority", "TagId", "Threshold" },
                values: new object[,]
                {
                    { 1, "IMM01.CushionLow", "BelowThreshold", 0.5, 90, true, "Yastık düşük", "Çek valfi ve malzeme beslemesini kontrol et; son parçaları karantinaya al", "High", 2, 3.0 },
                    { 2, "IMM01.MoldTemperatureDeviation", "DeviationFromTarget", 1.0, 30, true, "Kalıp sıcaklığı sapması", "TCU su akışını ve hortumları kontrol et", "Medium", 5, 5.0 },
                    { 3, "IMM01.HydraulicOilHigh", "AboveThreshold", 2.0, 30, true, "Hidrolik yağ sıcaklığı yüksek", "Soğutma suyunu kontrol et; bakımı çağır", "High", 6, 55.0 },
                    { 4, "IMM01.CycleTimeDrift", "AboveThreshold", 0.5, 150, true, "Çevrim süresi kayması", "Kalıp açma ve robot zamanlamasını incele", "Low", 1, 30.800000000000001 },
                    { 5, "IMM02.CushionLow", "BelowThreshold", 0.5, 90, true, "Yastık düşük", "Çek valfi ve malzeme beslemesini kontrol et; son parçaları karantinaya al", "High", 12, 3.0 },
                    { 6, "IMM02.MoldTemperatureDeviation", "DeviationFromTarget", 1.0, 30, true, "Kalıp sıcaklığı sapması", "TCU su akışını ve hortumları kontrol et", "Medium", 15, 5.0 },
                    { 7, "IMM02.HydraulicOilHigh", "AboveThreshold", 2.0, 30, true, "Hidrolik yağ sıcaklığı yüksek", "Soğutma suyunu kontrol et; bakımı çağır", "High", 16, 55.0 },
                    { 8, "IMM02.CycleTimeDrift", "AboveThreshold", 0.5, 150, true, "Çevrim süresi kayması", "Kalıp açma ve robot zamanlamasını incele", "Low", 11, 30.800000000000001 },
                    { 9, "IMM03.CushionLow", "BelowThreshold", 0.5, 90, true, "Yastık düşük", "Çek valfi ve malzeme beslemesini kontrol et; son parçaları karantinaya al", "High", 22, 3.0 },
                    { 10, "IMM03.MoldTemperatureDeviation", "DeviationFromTarget", 1.0, 30, true, "Kalıp sıcaklığı sapması", "TCU su akışını ve hortumları kontrol et", "Medium", 25, 5.0 },
                    { 11, "IMM03.HydraulicOilHigh", "AboveThreshold", 2.0, 30, true, "Hidrolik yağ sıcaklığı yüksek", "Soğutma suyunu kontrol et; bakımı çağır", "High", 26, 55.0 },
                    { 12, "IMM03.CycleTimeDrift", "AboveThreshold", 0.5, 150, true, "Çevrim süresi kayması", "Kalıp açma ve robot zamanlamasını incele", "Low", 21, 30.800000000000001 },
                    { 13, "IMM04.CushionLow", "BelowThreshold", 0.5, 90, true, "Yastık düşük", "Çek valfi ve malzeme beslemesini kontrol et; son parçaları karantinaya al", "High", 32, 3.0 },
                    { 14, "IMM04.MoldTemperatureDeviation", "DeviationFromTarget", 1.0, 30, true, "Kalıp sıcaklığı sapması", "TCU su akışını ve hortumları kontrol et", "Medium", 35, 5.0 },
                    { 15, "IMM04.HydraulicOilHigh", "AboveThreshold", 2.0, 30, true, "Hidrolik yağ sıcaklığı yüksek", "Soğutma suyunu kontrol et; bakımı çağır", "High", 36, 55.0 },
                    { 16, "IMM04.CycleTimeDrift", "AboveThreshold", 0.5, 150, true, "Çevrim süresi kayması", "Kalıp açma ve robot zamanlamasını incele", "Low", 31, 30.800000000000001 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "AlarmDefinitions",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 19);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 23);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 24);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 27);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 28);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 29);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 30);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 33);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 34);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 37);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 38);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 39);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 40);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 22);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 26);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 31);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 32);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 35);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 36);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 41);

            migrationBuilder.DeleteData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Machines",
                keyColumn: "Id",
                keyValue: 4);
        }
    }
}
