using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RuralHealthcare.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditQueueReferralFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                table: "Referrals",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "ClinicalSummary",
                table: "Referrals",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<Guid>(
                name: "ClinicId",
                table: "Referrals",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompletionNotes",
                table: "Referrals",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedById",
                table: "Referrals",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpiresAt",
                table: "Referrals",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsUrgent",
                table: "Referrals",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Referrals",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferralCode",
                table: "Referrals",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ReferralDate",
                table: "Referrals",
                type: "timestamp without time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "SpecialtyRequired",
                table: "Referrals",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RiskScore",
                table: "Patients",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "RiskScoreCalculatedAt",
                table: "Patients",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserEmail = table.Column<string>(type: "text", nullable: true),
                    UserName = table.Column<string>(type: "text", nullable: true),
                    Action = table.Column<string>(type: "text", nullable: false),
                    ResourceType = table.Column<string>(type: "text", nullable: false),
                    ResourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    IpAddress = table.Column<string>(type: "text", nullable: true),
                    Details = table.Column<string>(type: "text", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "NotificationQueue",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "text", nullable: false),
                    Recipient = table.Column<string>(type: "text", nullable: false),
                    Subject = table.Column<string>(type: "text", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    RetryCount = table.Column<int>(type: "integer", nullable: false),
                    ScheduledFor = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    SentAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationQueue", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationQueue_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StockForecasts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClinicId = table.Column<Guid>(type: "uuid", nullable: false),
                    MedicationName = table.Column<string>(type: "text", nullable: false),
                    CurrentStock = table.Column<int>(type: "integer", nullable: false),
                    AverageDailyConsumption = table.Column<double>(type: "double precision", nullable: false),
                    DaysUntilStockout = table.Column<int>(type: "integer", nullable: false),
                    PredictedStockoutDate = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    RecommendedReorderQuantity = table.Column<int>(type: "integer", nullable: false),
                    ForecastGeneratedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    AlertSent = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockForecasts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockForecasts_Clinics_ClinicId",
                        column: x => x.ClinicId,
                        principalTable: "Clinics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Referrals_ClinicId",
                table: "Referrals",
                column: "ClinicId");

            migrationBuilder.CreateIndex(
                name: "IX_Referrals_CreatedById",
                table: "Referrals",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ResourceType_ResourceId",
                table: "AuditLogs",
                columns: new[] { "ResourceType", "ResourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Timestamp",
                table: "AuditLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationQueue_PatientId",
                table: "NotificationQueue",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationQueue_Status_ScheduledFor",
                table: "NotificationQueue",
                columns: new[] { "Status", "ScheduledFor" });

            migrationBuilder.CreateIndex(
                name: "IX_StockForecasts_ClinicId_MedicationName_ForecastGeneratedAt",
                table: "StockForecasts",
                columns: new[] { "ClinicId", "MedicationName", "ForecastGeneratedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Referrals_Clinics_ClinicId",
                table: "Referrals",
                column: "ClinicId",
                principalTable: "Clinics",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Referrals_Users_CreatedById",
                table: "Referrals",
                column: "CreatedById",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Referrals_Clinics_ClinicId",
                table: "Referrals");

            migrationBuilder.DropForeignKey(
                name: "FK_Referrals_Users_CreatedById",
                table: "Referrals");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "NotificationQueue");

            migrationBuilder.DropTable(
                name: "StockForecasts");

            migrationBuilder.DropIndex(
                name: "IX_Referrals_ClinicId",
                table: "Referrals");

            migrationBuilder.DropIndex(
                name: "IX_Referrals_CreatedById",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "ClinicId",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "CompletionNotes",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "ExpiresAt",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "IsUrgent",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "ReferralCode",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "ReferralDate",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "SpecialtyRequired",
                table: "Referrals");

            migrationBuilder.DropColumn(
                name: "RiskScore",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "RiskScoreCalculatedAt",
                table: "Patients");

            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                table: "Referrals",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ClinicalSummary",
                table: "Referrals",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
