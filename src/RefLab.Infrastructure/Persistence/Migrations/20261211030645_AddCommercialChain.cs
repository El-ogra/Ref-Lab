using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RefLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCommercialChain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "ReferringParties",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "AmendedAt",
                table: "Payments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AmendedBy",
                table: "Payments",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AmendedByOperatorId",
                table: "Payments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsHiddenFromAccounting",
                table: "Patients",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AdditiveChargeComment",
                table: "PatientOrders",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AdditiveCharge_Amount",
                table: "PatientOrders",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AdditiveCharge_CurrencyCode",
                table: "PatientOrders",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CommissionAmount_Amount",
                table: "PatientOrders",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CommissionAmount_CurrencyCode",
                table: "PatientOrders",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PriceMethod",
                table: "OrderTests",
                type: "nvarchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MaximumDiscountPercent",
                table: "Operators",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSettlementRequiredForPrinting",
                table: "LaboratorySettings",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Kind",
                table: "ReferringParties");

            migrationBuilder.DropColumn(
                name: "AmendedAt",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "AmendedBy",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "AmendedByOperatorId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "IsHiddenFromAccounting",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "AdditiveChargeComment",
                table: "PatientOrders");

            migrationBuilder.DropColumn(
                name: "AdditiveCharge_Amount",
                table: "PatientOrders");

            migrationBuilder.DropColumn(
                name: "AdditiveCharge_CurrencyCode",
                table: "PatientOrders");

            migrationBuilder.DropColumn(
                name: "CommissionAmount_Amount",
                table: "PatientOrders");

            migrationBuilder.DropColumn(
                name: "CommissionAmount_CurrencyCode",
                table: "PatientOrders");

            migrationBuilder.DropColumn(
                name: "PriceMethod",
                table: "OrderTests");

            migrationBuilder.DropColumn(
                name: "MaximumDiscountPercent",
                table: "Operators");

            migrationBuilder.DropColumn(
                name: "IsSettlementRequiredForPrinting",
                table: "LaboratorySettings");
        }
    }
}
