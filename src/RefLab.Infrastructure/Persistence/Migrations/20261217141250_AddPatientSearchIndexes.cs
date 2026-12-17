using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RefLab.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPatientSearchIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Patients_Age",
                table: "Patients",
                column: "Age");

            migrationBuilder.CreateIndex(
                name: "IX_Patients_Mobile",
                table: "Patients",
                column: "Mobile");

            migrationBuilder.CreateIndex(
                name: "IX_Patients_Phone",
                table: "Patients",
                column: "Phone");

            migrationBuilder.CreateIndex(
                name: "IX_Patients_ReferringPhysicianCode",
                table: "Patients",
                column: "ReferringPhysicianCode");

            migrationBuilder.CreateIndex(
                name: "IX_Patients_Sex",
                table: "Patients",
                column: "Sex");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Patients_Age",
                table: "Patients");

            migrationBuilder.DropIndex(
                name: "IX_Patients_Mobile",
                table: "Patients");

            migrationBuilder.DropIndex(
                name: "IX_Patients_Phone",
                table: "Patients");

            migrationBuilder.DropIndex(
                name: "IX_Patients_ReferringPhysicianCode",
                table: "Patients");

            migrationBuilder.DropIndex(
                name: "IX_Patients_Sex",
                table: "Patients");
        }
    }
}
