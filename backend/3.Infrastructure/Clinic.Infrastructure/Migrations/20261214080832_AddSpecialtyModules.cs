using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSpecialtyModules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DentalChartEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EncounterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ToothNumber = table.Column<int>(type: "int", nullable: false),
                    Finding = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Surface = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: true),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DentalChartEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DentalChartEntries_Encounters_EncounterId",
                        column: x => x.EncounterId,
                        principalTable: "Encounters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PregnancyRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DoctorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LmpDate = table.Column<DateTime>(type: "date", nullable: true),
                    Edd = table.Column<DateTime>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PregnancyRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PregnancyRecords_Doctors_DoctorId",
                        column: x => x.DoctorId,
                        principalTable: "Doctors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PregnancyRecords_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UltrasoundReports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PatientId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EncounterId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Region = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Findings = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Impression = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ExaminedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UltrasoundReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UltrasoundReports_Encounters_EncounterId",
                        column: x => x.EncounterId,
                        principalTable: "Encounters",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UltrasoundReports_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrenatalVisits",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PregnancyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitDate = table.Column<DateTime>(type: "date", nullable: false),
                    GestationalWeek = table.Column<int>(type: "int", nullable: false),
                    FundalHeightCm = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: true),
                    FetalHeartBpm = table.Column<int>(type: "int", nullable: true),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrenatalVisits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrenatalVisits_PregnancyRecords_PregnancyId",
                        column: x => x.PregnancyId,
                        principalTable: "PregnancyRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DentalChartEntries_EncounterId_ToothNumber",
                table: "DentalChartEntries",
                columns: new[] { "EncounterId", "ToothNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_PregnancyRecords_DoctorId",
                table: "PregnancyRecords",
                column: "DoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_PregnancyRecords_PatientId_Status",
                table: "PregnancyRecords",
                columns: new[] { "PatientId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PrenatalVisits_PregnancyId_VisitDate",
                table: "PrenatalVisits",
                columns: new[] { "PregnancyId", "VisitDate" });

            migrationBuilder.CreateIndex(
                name: "IX_UltrasoundReports_EncounterId",
                table: "UltrasoundReports",
                column: "EncounterId");

            migrationBuilder.CreateIndex(
                name: "IX_UltrasoundReports_PatientId_ExaminedAt",
                table: "UltrasoundReports",
                columns: new[] { "PatientId", "ExaminedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DentalChartEntries");

            migrationBuilder.DropTable(
                name: "PrenatalVisits");

            migrationBuilder.DropTable(
                name: "UltrasoundReports");

            migrationBuilder.DropTable(
                name: "PregnancyRecords");
        }
    }
}
