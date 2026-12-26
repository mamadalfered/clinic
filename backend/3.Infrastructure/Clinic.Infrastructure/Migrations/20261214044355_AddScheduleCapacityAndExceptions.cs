using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduleCapacityAndExceptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClinicAppointments_DoctorId_StartAtUtc",
                table: "ClinicAppointments");

            migrationBuilder.AddColumn<int>(
                name: "CapacityPerSlot",
                table: "DoctorSchedules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsPublished",
                table: "DoctorSchedules",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ValidFrom",
                table: "DoctorSchedules",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ValidTo",
                table: "DoctorSchedules",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ScheduleExceptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateTime>(type: "date", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time(0)", nullable: true),
                    EndTime = table.Column<TimeOnly>(type: "time(0)", nullable: true),
                    SlotMinutes = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleExceptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScheduleExceptions_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAppointments_DoctorId_StartAtUtc",
                table: "ClinicAppointments",
                columns: new[] { "DoctorId", "StartAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleExceptions_DoctorId_Date",
                table: "ScheduleExceptions",
                columns: new[] { "DoctorId", "Date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScheduleExceptions");

            migrationBuilder.DropIndex(
                name: "IX_ClinicAppointments_DoctorId_StartAtUtc",
                table: "ClinicAppointments");

            migrationBuilder.DropColumn(
                name: "CapacityPerSlot",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "IsPublished",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "ValidFrom",
                table: "DoctorSchedules");

            migrationBuilder.DropColumn(
                name: "ValidTo",
                table: "DoctorSchedules");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAppointments_DoctorId_StartAtUtc",
                table: "ClinicAppointments",
                columns: new[] { "DoctorId", "StartAtUtc" },
                unique: true,
                filter: "[Status] <> 'cancelled' AND [Status] <> 'noShow'");
        }
    }
}
