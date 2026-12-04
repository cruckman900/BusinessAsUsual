using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Platform.Infrastructure.Data.Migrations.SqlServer
{
    /// <inheritdoc />
    public partial class LinkAdminUserToEmployee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Links the seeded demo admin User (admin@businessasusual.com) to a dedicated HR
            // Employee record (see HR.API.Seeding.HRSeeder) so the "employee_id" auth cookie
            // claim (SharedAuthDefaults.EmployeeIdClaimType) resolves to a real employee and the
            // footer TimeClock widget can post punches under the admin's own identity instead of
            // a placeholder "admin" string that failed Guid model binding on HR.API.
            migrationBuilder.Sql(
                "UPDATE Users SET EmployeeId = '00000000-0000-0000-0000-00000000ad00' " +
                "WHERE Id = '99999999-9999-9999-9999-999999999999';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE Users SET EmployeeId = NULL " +
                "WHERE Id = '99999999-9999-9999-9999-999999999999';");
        }
    }
}
