using HospitalSystem.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HospitalSystem.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261222120000_AddDoctorGoogleCalendarConnections")]
public sealed class AddDoctorGoogleCalendarConnections : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "google_calendar_email",
            table: "doctors",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "google_refresh_token_protected",
            table: "doctors",
            type: "text",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "google_calendar_email", table: "doctors");
        migrationBuilder.DropColumn(name: "google_refresh_token_protected", table: "doctors");
    }
}
