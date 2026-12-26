using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentSlotUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClinicAppointments_DoctorId_StartAtUtc",
                table: "ClinicAppointments");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAppointments_DoctorId_StartAtUtc",
                table: "ClinicAppointments",
                columns: new[] { "DoctorId", "StartAtUtc" },
                unique: true,
                filter: "[Status] <> 'cancelled' AND [Status] <> 'noShow'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClinicAppointments_DoctorId_StartAtUtc",
                table: "ClinicAppointments");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicAppointments_DoctorId_StartAtUtc",
                table: "ClinicAppointments",
                columns: new[] { "DoctorId", "StartAtUtc" });
        }
    }
}
