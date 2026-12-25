using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace InjectionHmi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkOrdersAndDowntime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WorkOrderId",
                table: "ProductionCycles",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DowntimeReasons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DowntimeReasons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Material = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    IdealCycleTimeSeconds = table.Column<double>(type: "float", nullable: false),
                    CavityCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DowntimeEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MachineId = table.Column<int>(type: "int", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    ReasonId = table.Column<int>(type: "int", nullable: true),
                    ReasonAssignedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ReasonAssignedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DowntimeEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DowntimeEvents_DowntimeReasons_ReasonId",
                        column: x => x.ReasonId,
                        principalTable: "DowntimeReasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DowntimeEvents_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    MachineId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    PlannedQuantity = table.Column<int>(type: "int", nullable: false),
                    GoodQuantity = table.Column<int>(type: "int", nullable: false),
                    ScrapQuantity = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkOrders_Machines_MachineId",
                        column: x => x.MachineId,
                        principalTable: "Machines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkOrders_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "DowntimeReasons",
                columns: new[] { "Id", "Category", "Code", "Name" },
                values: new object[,]
                {
                    { 1, "Planned", "Break", "Mola" },
                    { 2, "Planned", "PlannedMaintenance", "Planlı bakım" },
                    { 3, "Planned", "MoldChange", "Kalıp değişimi" },
                    { 4, "Unplanned", "MachineBreakdown", "Makine arızası" },
                    { 5, "Unplanned", "MoldBreakdown", "Kalıp arızası" },
                    { 6, "Unplanned", "MaterialShortage", "Malzeme bekleme" },
                    { 7, "Unplanned", "QualityHold", "Kalite onayı bekleme" },
                    { 8, "Unplanned", "NoOperator", "Operatör yok" }
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "CavityCount", "Code", "IdealCycleTimeSeconds", "Material", "Name" },
                values: new object[,]
                {
                    { 1, 1, "P-1001", 28.0, "PP", "Kapak" },
                    { 2, 1, "P-1002", 28.0, "ABS", "Bağlantı parçası" },
                    { 3, 1, "P-1003", 28.0, "PC", "Muhafaza" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCycles_WorkOrderId",
                table: "ProductionCycles",
                column: "WorkOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_DowntimeEvents_MachineId_StartedAt",
                table: "DowntimeEvents",
                columns: new[] { "MachineId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DowntimeEvents_ReasonId",
                table: "DowntimeEvents",
                column: "ReasonId");

            migrationBuilder.CreateIndex(
                name: "IX_DowntimeReasons_Code",
                table: "DowntimeReasons",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_Code",
                table: "Products",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_MachineId_Status",
                table: "WorkOrders",
                columns: new[] { "MachineId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_OrderNumber",
                table: "WorkOrders",
                column: "OrderNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_ProductId",
                table: "WorkOrders",
                column: "ProductId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionCycles_WorkOrders_WorkOrderId",
                table: "ProductionCycles",
                column: "WorkOrderId",
                principalTable: "WorkOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductionCycles_WorkOrders_WorkOrderId",
                table: "ProductionCycles");

            migrationBuilder.DropTable(
                name: "DowntimeEvents");

            migrationBuilder.DropTable(
                name: "WorkOrders");

            migrationBuilder.DropTable(
                name: "DowntimeReasons");

            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.DropIndex(
                name: "IX_ProductionCycles_WorkOrderId",
                table: "ProductionCycles");

            migrationBuilder.DropColumn(
                name: "WorkOrderId",
                table: "ProductionCycles");
        }
    }
}
