using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RefLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLaboratoryConfigurationAndQualitativeOutcomes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "AgeBand_Unit",
                table: "ReferenceRanges",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "QualitativeClassification",
                table: "OrderTests",
                type: "int",
                nullable: true);

            // The currency of an installation that has not chosen one is the
            // currency its existing catalogue and its existing orders are in.
            // The column therefore carries that currency for the rows that
            // already exist, and the laboratory changes it when it wants to
            // bill in another one.
            migrationBuilder.AddColumn<string>(
                name: "DefaultCurrencyCode",
                table: "LaboratorySettings",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "EGP");

            migrationBuilder.CreateTable(
                name: "CoagulationProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    InstrumentManufacturer = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    InstrumentModel = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ReagentManufacturer = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ReagentProduct = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ReagentLotNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    InternationalSensitivityIndex = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    MeanNormalProthrombinTime = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    MeanNormalProthrombinTimeUnit = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    MeasurementMethod = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    SourceDocument = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewState = table.Column<int>(type: "int", nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoagulationProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HaematocritProfiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Method = table.Column<int>(type: "int", nullable: false),
                    HaemoglobinMultiplier = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    MultiplierUnit = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    SourceDocument = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReviewState = table.Column<int>(type: "int", nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HaematocritProfiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TestOutcomes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    TestCode = table.Column<int>(type: "int", nullable: false),
                    OutcomeText = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Classification = table.Column<int>(type: "int", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ReviewState = table.Column<int>(type: "int", nullable: false),
                    Origin = table.Column<int>(type: "int", nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestOutcomes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CoagulationProfiles_ReagentLotNumber",
                table: "CoagulationProfiles",
                column: "ReagentLotNumber");

            migrationBuilder.CreateIndex(
                name: "IX_TestOutcomes_TestCode",
                table: "TestOutcomes",
                column: "TestCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CoagulationProfiles");

            migrationBuilder.DropTable(
                name: "HaematocritProfiles");

            migrationBuilder.DropTable(
                name: "TestOutcomes");

            migrationBuilder.DropColumn(
                name: "QualitativeClassification",
                table: "OrderTests");

            migrationBuilder.DropColumn(
                name: "DefaultCurrencyCode",
                table: "LaboratorySettings");

            migrationBuilder.AlterColumn<int>(
                name: "AgeBand_Unit",
                table: "ReferenceRanges",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
