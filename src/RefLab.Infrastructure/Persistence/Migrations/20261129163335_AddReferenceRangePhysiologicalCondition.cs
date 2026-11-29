using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RefLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReferenceRangePhysiologicalCondition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConditionCode",
                table: "ReferenceRanges",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConditionCode",
                table: "Patients",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReferenceSnapshot_BandKind",
                table: "OrderTests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceSnapshot_ConditionCode",
                table: "OrderTests",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConditionCode",
                table: "ReferenceRanges");

            migrationBuilder.DropColumn(
                name: "ConditionCode",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "ReferenceSnapshot_BandKind",
                table: "OrderTests");

            migrationBuilder.DropColumn(
                name: "ReferenceSnapshot_ConditionCode",
                table: "OrderTests");
        }
    }
}
