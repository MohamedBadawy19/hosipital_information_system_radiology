using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddDoctorAndAdminRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_users_role_id",
                table: "users");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_role_id",
                table: "users",
                sql: "role_id IN (1, 2, 3, 4)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_users_role_id",
                table: "users");

            migrationBuilder.AddCheckConstraint(
                name: "ck_users_role_id",
                table: "users",
                sql: "role_id IN (1, 2)");
        }
    }
}
