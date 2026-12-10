using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RefLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPersistenceFoundations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PriceLists_TestSimpleName_PriceListName",
                table: "PriceLists");

            migrationBuilder.AddColumn<int>(
                name: "OperatorId",
                table: "Payments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OperatorName",
                table: "Payments",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ConcurrencyToken",
                table: "Patients",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "ConcurrencyToken",
                table: "PatientOrders",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "CreatedByOperatorId",
                table: "PatientOrders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ConcurrencyToken",
                table: "OrderTests",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "CreatedByOperatorId",
                table: "OrderTests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EditedByOperatorId",
                table: "OrderTests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HandedOverByOperatorId",
                table: "OrderTests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreviousUserOperatorId",
                table: "OrderTests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PrintedByOperatorId",
                table: "OrderTests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FlagRenderingMode",
                table: "LaboratorySettings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "FooterColour",
                table: "LaboratorySettings",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HeaderColour",
                table: "LaboratorySettings",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LaboratoryContact",
                table: "LaboratorySettings",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LaboratoryName",
                table: "LaboratorySettings",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LaboratoryNameArabic",
                table: "LaboratorySettings",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LaboratoryStrapline",
                table: "LaboratorySettings",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LaboratorySequences",
                columns: table => new
                {
                    Kind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    LastValue = table.Column<long>(type: "bigint", nullable: false),
                    Origin = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LaboratorySequences", x => x.Kind);
                });

            migrationBuilder.CreateTable(
                name: "TestComments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    TestCode = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestComments", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TestComments_TestCode",
                table: "TestComments",
                column: "TestCode");

            // The two series of numbers the laboratory hands out are seeded
            // here, so that the series exist before the first document is
            // issued. The report series starts from the origin the laboratory
            // configured, or from the last report number already issued when
            // that is higher; the receipt series starts from the last receipt
            // number already taken.
            migrationBuilder.Sql(
                "INSERT INTO LaboratorySequences (Kind, LastValue, Origin) " +
                "SELECT 'Report', " +
                "CASE WHEN ISNULL((SELECT MAX(SequenceNumber) FROM PrintAudits), 0) > " +
                "ISNULL((SELECT ReportSequenceStart FROM LaboratorySettings WHERE Id = 1), 1984) - 1 " +
                "THEN ISNULL((SELECT MAX(SequenceNumber) FROM PrintAudits), 0) " +
                "ELSE ISNULL((SELECT ReportSequenceStart FROM LaboratorySettings WHERE Id = 1), 1984) - 1 END, " +
                "ISNULL((SELECT ReportSequenceStart FROM LaboratorySettings WHERE Id = 1), 1984) " +
                "WHERE NOT EXISTS (SELECT 1 FROM LaboratorySequences WHERE Kind = 'Report');");

            migrationBuilder.Sql(
                "INSERT INTO LaboratorySequences (Kind, LastValue, Origin) " +
                "SELECT 'Payment', ISNULL((SELECT MAX(Number) FROM Payments), 0), 1 " +
                "WHERE NOT EXISTS (SELECT 1 FROM LaboratorySequences WHERE Kind = 'Payment');");

            // The audit trail of the rows that existed before this migration
            // carries no operator: the identifier is left null, because an
            // identifier that was never recorded must not be invented, and the
            // name is set to the same 'unknown' the product writes when it
            // cannot attribute an action. A backfilled row is therefore read
            // as unattributed, and never as the work of an operator.
            migrationBuilder.Sql(
                "UPDATE Payments SET OperatorName = 'unknown' WHERE OperatorName IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LaboratorySequences");

            migrationBuilder.DropTable(
                name: "TestComments");

            migrationBuilder.DropColumn(
                name: "OperatorId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "OperatorName",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ConcurrencyToken",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "ConcurrencyToken",
                table: "PatientOrders");

            migrationBuilder.DropColumn(
                name: "CreatedByOperatorId",
                table: "PatientOrders");

            migrationBuilder.DropColumn(
                name: "ConcurrencyToken",
                table: "OrderTests");

            migrationBuilder.DropColumn(
                name: "CreatedByOperatorId",
                table: "OrderTests");

            migrationBuilder.DropColumn(
                name: "EditedByOperatorId",
                table: "OrderTests");

            migrationBuilder.DropColumn(
                name: "HandedOverByOperatorId",
                table: "OrderTests");

            migrationBuilder.DropColumn(
                name: "PreviousUserOperatorId",
                table: "OrderTests");

            migrationBuilder.DropColumn(
                name: "PrintedByOperatorId",
                table: "OrderTests");

            migrationBuilder.DropColumn(
                name: "FlagRenderingMode",
                table: "LaboratorySettings");

            migrationBuilder.DropColumn(
                name: "FooterColour",
                table: "LaboratorySettings");

            migrationBuilder.DropColumn(
                name: "HeaderColour",
                table: "LaboratorySettings");

            migrationBuilder.DropColumn(
                name: "LaboratoryContact",
                table: "LaboratorySettings");

            migrationBuilder.DropColumn(
                name: "LaboratoryName",
                table: "LaboratorySettings");

            migrationBuilder.DropColumn(
                name: "LaboratoryNameArabic",
                table: "LaboratorySettings");

            migrationBuilder.DropColumn(
                name: "LaboratoryStrapline",
                table: "LaboratorySettings");

            migrationBuilder.CreateIndex(
                name: "IX_PriceLists_TestSimpleName_PriceListName",
                table: "PriceLists",
                columns: new[] { "TestSimpleName", "PriceListName" });
        }
    }
}
