using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mining.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class FixSafetyIncidentCascade : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SafetyIncidents_Equipment_EquipmentId",
                table: "SafetyIncidents");

            migrationBuilder.AddForeignKey(
                name: "FK_SafetyIncidents_Equipment_EquipmentId",
                table: "SafetyIncidents",
                column: "EquipmentId",
                principalTable: "Equipment",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SafetyIncidents_Equipment_EquipmentId",
                table: "SafetyIncidents");

            migrationBuilder.AddForeignKey(
                name: "FK_SafetyIncidents_Equipment_EquipmentId",
                table: "SafetyIncidents",
                column: "EquipmentId",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
