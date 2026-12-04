using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HR.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class AddTimesheetUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_WorkDate",
                table: "Timesheets");

            migrationBuilder.DropIndex(
                name: "IX_DepartmentManagers_EndDate",
                table: "DepartmentManagers");

            migrationBuilder.AlterColumn<Guid>(
                name: "TimesheetId",
                table: "TimeEntries",
                type: "TEXT",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "TEXT");

            migrationBuilder.CreateIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_WorkDate",
                table: "Timesheets",
                columns: new[] { "CompanyId", "EmployeeId", "WorkDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_WorkDate",
                table: "Timesheets");

            migrationBuilder.AlterColumn<Guid>(
                name: "TimesheetId",
                table: "TimeEntries",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_WorkDate",
                table: "Timesheets",
                columns: new[] { "CompanyId", "EmployeeId", "WorkDate" });

            migrationBuilder.CreateIndex(
                name: "IX_DepartmentManagers_EndDate",
                table: "DepartmentManagers",
                column: "EndDate");
        }
    }
}
