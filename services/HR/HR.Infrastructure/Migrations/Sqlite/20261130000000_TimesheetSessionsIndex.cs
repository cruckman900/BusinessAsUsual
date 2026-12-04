using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HR.Infrastructure.Migrations.Sqlite
{
    /// <inheritdoc />
    public partial class TimesheetSessionsIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The old (CompanyId, EmployeeId, WorkDate) unique index prevented split
            // shifts (more than one session starting the same day) and overnight
            // shifts (WorkDate is now the session *start* date only). Replace it with
            // a non-unique index for querying, plus a filtered unique index that only
            // enforces "at most one Open session per employee at a time".
            migrationBuilder.DropIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_WorkDate",
                table: "Timesheets");

            migrationBuilder.CreateIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_WorkDate",
                table: "Timesheets",
                columns: new[] { "CompanyId", "EmployeeId", "WorkDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_OpenSession",
                table: "Timesheets",
                columns: new[] { "CompanyId", "EmployeeId" },
                unique: true,
                filter: "\"Status\" = 'Open'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_OpenSession",
                table: "Timesheets");

            migrationBuilder.DropIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_WorkDate",
                table: "Timesheets");

            migrationBuilder.CreateIndex(
                name: "IX_Timesheets_CompanyId_EmployeeId_WorkDate",
                table: "Timesheets",
                columns: new[] { "CompanyId", "EmployeeId", "WorkDate" },
                unique: true);
        }
    }
}
