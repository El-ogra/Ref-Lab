using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RefLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WidenCatalogueColumnsForCarriedContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The two unit names of a conversion factor are part of its
            // primary key, so the key is dropped before the columns are
            // widened and is put back afterwards. The rows are not lost: the
            // key is put back over the same three columns, over the same
            // rows.
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_ConversionFactors') "
                + "ALTER TABLE [ConversionFactors] DROP CONSTRAINT [PK_ConversionFactors];");

            migrationBuilder.AlterColumn<string>(
                name: "ToUnit",
                table: "ConversionFactors",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(16)",
                oldMaxLength: 16);

            migrationBuilder.AlterColumn<string>(
                name: "FromUnit",
                table: "ConversionFactors",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(16)",
                oldMaxLength: 16);

            migrationBuilder.Sql(
                "ALTER TABLE [ConversionFactors] ADD CONSTRAINT [PK_ConversionFactors] "
                + "PRIMARY KEY ([TestSimpleName], [FromUnit], [ToUnit]);");

            // The shipped catalogue carries abbreviations of up to 50
            // characters and barcode symbols of up to 35, and unit names of up
            // to 30. The columns are widened to hold the content that is
            // actually carried; no content is shortened, renamed or dropped,
            // and widening a column rewrites no row.
            migrationBuilder.AlterColumn<string>(
                name: "BarcodeSymbol",
                table: "TestDefinitions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Abbreviation",
                table: "TestDefinitions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(16)",
                oldMaxLength: 16,
                oldNullable: true);

            // The unique indexes over the accession number and over the
            // barcode are NOT touched here. The migrations of Phase 3 already
            // created them, unique and filtered over the rows that carry a
            // value, which is what the model now declares as well. The model
            // declares them so that a schema built from the model — the
            // schema the test harness builds — and a schema built by the
            // migrations behave the same way. Replacing the indexes here
            // would create the same index twice in the chain.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The rollback narrows the columns again. It refuses the rows
            // that no longer fit the narrower column instead of truncating
            // them, because clinical content is not shortened to make a
            // column fit.
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_ConversionFactors') "
                + "ALTER TABLE [ConversionFactors] DROP CONSTRAINT [PK_ConversionFactors];");

            migrationBuilder.AlterColumn<string>(
                name: "ToUnit",
                table: "ConversionFactors",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<string>(
                name: "FromUnit",
                table: "ConversionFactors",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32);

            migrationBuilder.Sql(
                "ALTER TABLE [ConversionFactors] ADD CONSTRAINT [PK_ConversionFactors] "
                + "PRIMARY KEY ([TestSimpleName], [FromUnit], [ToUnit]);");

            migrationBuilder.AlterColumn<string>(
                name: "BarcodeSymbol",
                table: "TestDefinitions",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Abbreviation",
                table: "TestDefinitions",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);
        }
    }
}
