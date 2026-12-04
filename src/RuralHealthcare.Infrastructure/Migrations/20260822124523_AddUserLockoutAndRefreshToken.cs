using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RuralHealthcare.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserLockoutAndRefreshToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // This migration converts every legacy SQLite TEXT/INTEGER/REAL column to
            // the proper PostgreSQL types.  PostgreSQL requires explicit USING clauses
            // for every cast that cannot be done implicitly.
            //
            // Strategy:
            //   1. Drop every cross-table FK constraint.
            //   2. Convert all columns table-by-table.
            //   3. Restore FK constraints.
            //   4. Add new columns (FailedLoginAttempts, etc.).

            // ── 1. Drop all FK constraints ────────────────────────────────────────
            migrationBuilder.Sql(@"
                ALTER TABLE ""PasswordResetTokens"" DROP CONSTRAINT ""FK_PasswordResetTokens_Users_UserId"";
                ALTER TABLE ""Appointments"" DROP CONSTRAINT ""FK_Appointments_Clinics_ClinicId"";
                ALTER TABLE ""Appointments"" DROP CONSTRAINT ""FK_Appointments_Patients_PatientId"";
                ALTER TABLE ""EmergencyCalls"" DROP CONSTRAINT ""FK_EmergencyCalls_Patients_PatientId"";
                ALTER TABLE ""Medications"" DROP CONSTRAINT ""FK_Medications_Patients_PatientId"";
                ALTER TABLE ""MedicationLogs"" DROP CONSTRAINT ""FK_MedicationLogs_Medications_MedicationId"";
                ALTER TABLE ""Patients"" DROP CONSTRAINT ""FK_Patients_Clinics_ClinicId"";
            ");

            // ── 2. Convert columns ────────────────────────────────────────────────

            // Clinics (must go first — referenced by others)
            migrationBuilder.Sql(@"
                ALTER TABLE ""Clinics""
                    ALTER COLUMN ""Id""          TYPE uuid    USING ""Id""::uuid,
                    ALTER COLUMN ""IsActive""    TYPE boolean USING CASE WHEN ""IsActive""    = 1 THEN true ELSE false END,
                    ALTER COLUMN ""HasAmbulance"" TYPE boolean USING CASE WHEN ""HasAmbulance"" = 1 THEN true ELSE false END,
                    ALTER COLUMN ""CreatedAt""   TYPE timestamp without time zone USING ""CreatedAt""::timestamp without time zone,
                    ALTER COLUMN ""Latitude""    TYPE double precision USING ""Latitude""::double precision,
                    ALTER COLUMN ""Longitude""   TYPE double precision USING ""Longitude""::double precision;
            ");

            migrationBuilder.AddColumn<string>(
                name: "Services",
                table: "Clinics",
                type: "text",
                nullable: false,
                defaultValue: "");

            // Users
            migrationBuilder.Sql(@"
                ALTER TABLE ""Users""
                    ALTER COLUMN ""Id""                     TYPE uuid    USING ""Id""::uuid,
                    ALTER COLUMN ""ClinicId""               TYPE uuid    USING CASE WHEN ""ClinicId"" IS NULL THEN NULL ELSE ""ClinicId""::uuid END,
                    ALTER COLUMN ""IsActive""               TYPE boolean USING CASE WHEN ""IsActive""               = 1 THEN true ELSE false END,
                    ALTER COLUMN ""RequirePasswordChange""  TYPE boolean USING CASE WHEN ""RequirePasswordChange""  = 1 THEN true ELSE false END,
                    ALTER COLUMN ""CreatedAt""              TYPE timestamp without time zone USING ""CreatedAt""::timestamp without time zone,
                    ALTER COLUMN ""LastLoginAt""            TYPE timestamp without time zone USING CASE WHEN ""LastLoginAt"" IS NULL THEN NULL ELSE ""LastLoginAt""::timestamp without time zone END;
            ");

            // Patients
            migrationBuilder.Sql(@"
                ALTER TABLE ""Patients""
                    ALTER COLUMN ""Id""        TYPE uuid USING ""Id""::uuid,
                    ALTER COLUMN ""ClinicId""  TYPE uuid USING CASE WHEN ""ClinicId"" IS NULL THEN NULL ELSE ""ClinicId""::uuid END,
                    ALTER COLUMN ""CreatedAt"" TYPE timestamp without time zone USING ""CreatedAt""::timestamp without time zone,
                    ALTER COLUMN ""UpdatedAt"" TYPE timestamp without time zone USING CASE WHEN ""UpdatedAt"" IS NULL THEN NULL ELSE ""UpdatedAt""::timestamp without time zone END,
                    ALTER COLUMN ""DateOfBirth"" TYPE timestamp without time zone USING ""DateOfBirth""::timestamp without time zone,
                    ALTER COLUMN ""Latitude""  TYPE double precision USING CASE WHEN ""Latitude""  IS NULL THEN NULL ELSE ""Latitude""::double precision END,
                    ALTER COLUMN ""Longitude"" TYPE double precision USING CASE WHEN ""Longitude"" IS NULL THEN NULL ELSE ""Longitude""::double precision END;
            ");

            // Appointments
            migrationBuilder.Sql(@"
                ALTER TABLE ""Appointments""
                    ALTER COLUMN ""Reminder1DaySent"" DROP DEFAULT,
                    ALTER COLUMN ""Reminder3DaysSent"" DROP DEFAULT,
                    ALTER COLUMN ""ReminderSameDaySent"" DROP DEFAULT;

                ALTER TABLE ""Appointments""
                    ALTER COLUMN ""Id""                  TYPE uuid USING ""Id""::uuid,
                    ALTER COLUMN ""PatientId""           TYPE uuid USING ""PatientId""::uuid,
                    ALTER COLUMN ""ClinicId""            TYPE uuid USING CASE WHEN ""ClinicId"" IS NULL THEN NULL ELSE ""ClinicId""::uuid END,
                    ALTER COLUMN ""ScheduledDateTime""   TYPE timestamp without time zone USING ""ScheduledDateTime""::timestamp without time zone,
                    ALTER COLUMN ""CreatedAt""           TYPE timestamp without time zone USING ""CreatedAt""::timestamp without time zone,
                    ALTER COLUMN ""CompletedAt""         TYPE timestamp without time zone USING CASE WHEN ""CompletedAt"" IS NULL THEN NULL ELSE ""CompletedAt""::timestamp without time zone END,
                    ALTER COLUMN ""Reminder1DaySent""    TYPE boolean USING CASE WHEN ""Reminder1DaySent""    = 1 THEN true ELSE false END,
                    ALTER COLUMN ""Reminder3DaysSent""   TYPE boolean USING CASE WHEN ""Reminder3DaysSent""   = 1 THEN true ELSE false END,
                    ALTER COLUMN ""ReminderSameDaySent"" TYPE boolean USING CASE WHEN ""ReminderSameDaySent"" = 1 THEN true ELSE false END;

                ALTER TABLE ""Appointments""
                    ALTER COLUMN ""Reminder1DaySent"" SET DEFAULT false,
                    ALTER COLUMN ""Reminder3DaysSent"" SET DEFAULT false,
                    ALTER COLUMN ""ReminderSameDaySent"" SET DEFAULT false;
            ");

            // EmergencyCalls
            migrationBuilder.Sql(@"
                ALTER TABLE ""EmergencyCalls""
                    ALTER COLUMN ""Id""                  TYPE uuid USING ""Id""::uuid,
                    ALTER COLUMN ""PatientId""           TYPE uuid USING CASE WHEN ""PatientId""           IS NULL THEN NULL ELSE ""PatientId""::uuid END,
                    ALTER COLUMN ""AssignedAmbulanceId"" TYPE uuid USING CASE WHEN ""AssignedAmbulanceId"" IS NULL THEN NULL ELSE ""AssignedAmbulanceId""::uuid END,
                    ALTER COLUMN ""Latitude""            TYPE double precision USING CASE WHEN ""Latitude""  IS NULL THEN NULL ELSE ""Latitude""::double precision END,
                    ALTER COLUMN ""Longitude""           TYPE double precision USING CASE WHEN ""Longitude"" IS NULL THEN NULL ELSE ""Longitude""::double precision END,
                    ALTER COLUMN ""CallTime""            TYPE timestamp without time zone USING ""CallTime""::timestamp without time zone,
                    ALTER COLUMN ""DispatchedAt""        TYPE timestamp without time zone USING CASE WHEN ""DispatchedAt"" IS NULL THEN NULL ELSE ""DispatchedAt""::timestamp without time zone END,
                    ALTER COLUMN ""ArrivedAt""           TYPE timestamp without time zone USING CASE WHEN ""ArrivedAt""   IS NULL THEN NULL ELSE ""ArrivedAt""::timestamp without time zone END,
                    ALTER COLUMN ""CompletedAt""         TYPE timestamp without time zone USING CASE WHEN ""CompletedAt"" IS NULL THEN NULL ELSE ""CompletedAt""::timestamp without time zone END;
            ");

            migrationBuilder.AddColumn<bool>(
                name: "IsAnonymous",
                table: "EmergencyCalls",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "EmergencyCalls",
                type: "text",
                nullable: false,
                defaultValue: "");

            // Medications
            migrationBuilder.Sql(@"
                ALTER TABLE ""Medications""
                    ALTER COLUMN ""Id""        TYPE uuid USING ""Id""::uuid,
                    ALTER COLUMN ""PatientId"" TYPE uuid USING ""PatientId""::uuid,
                    ALTER COLUMN ""IsActive""  TYPE boolean USING CASE WHEN ""IsActive"" = 1 THEN true ELSE false END,
                    ALTER COLUMN ""CreatedAt"" TYPE timestamp without time zone USING ""CreatedAt""::timestamp without time zone,
                    ALTER COLUMN ""StartDate"" TYPE timestamp without time zone USING ""StartDate""::timestamp without time zone,
                    ALTER COLUMN ""EndDate""   TYPE timestamp without time zone USING CASE WHEN ""EndDate"" IS NULL THEN NULL ELSE ""EndDate""::timestamp without time zone END;
            ");

            // MedicationLogs
            migrationBuilder.Sql(@"
                ALTER TABLE ""MedicationLogs""
                    ALTER COLUMN ""Id""                TYPE uuid USING ""Id""::uuid,
                    ALTER COLUMN ""MedicationId""      TYPE uuid USING ""MedicationId""::uuid,
                    ALTER COLUMN ""RecordedByUserId""  TYPE uuid USING CASE WHEN ""RecordedByUserId"" IS NULL THEN NULL ELSE ""RecordedByUserId""::uuid END,
                    ALTER COLUMN ""WasTaken""          TYPE boolean USING CASE WHEN ""WasTaken"" = 1 THEN true ELSE false END,
                    ALTER COLUMN ""ScheduledTime""     TYPE timestamp without time zone USING ""ScheduledTime""::timestamp without time zone,
                    ALTER COLUMN ""TakenTime""         TYPE timestamp without time zone USING CASE WHEN ""TakenTime"" IS NULL THEN NULL ELSE ""TakenTime""::timestamp without time zone END;
            ");

            // PasswordResetTokens
            migrationBuilder.Sql(@"
                ALTER TABLE ""PasswordResetTokens""
                    ALTER COLUMN ""Id""        TYPE uuid USING ""Id""::uuid,
                    ALTER COLUMN ""UserId""    TYPE uuid USING ""UserId""::uuid,
                    ALTER COLUMN ""CreatedAt"" TYPE timestamp without time zone USING ""CreatedAt""::timestamp without time zone,
                    ALTER COLUMN ""ExpiresAt"" TYPE timestamp without time zone USING ""ExpiresAt""::timestamp without time zone,
                    ALTER COLUMN ""UsedAt""    TYPE timestamp without time zone USING CASE WHEN ""UsedAt"" IS NULL THEN NULL ELSE ""UsedAt""::timestamp without time zone END;
            ");

            // ── 3. Restore FK constraints ─────────────────────────────────────────
            migrationBuilder.Sql(@"
                ALTER TABLE ""PasswordResetTokens"" ADD CONSTRAINT ""FK_PasswordResetTokens_Users_UserId""
                    FOREIGN KEY (""UserId"") REFERENCES ""Users"" (""Id"") ON DELETE CASCADE;

                ALTER TABLE ""Appointments"" ADD CONSTRAINT ""FK_Appointments_Patients_PatientId""
                    FOREIGN KEY (""PatientId"") REFERENCES ""Patients"" (""Id"") ON DELETE CASCADE;

                ALTER TABLE ""Appointments"" ADD CONSTRAINT ""FK_Appointments_Clinics_ClinicId""
                    FOREIGN KEY (""ClinicId"") REFERENCES ""Clinics"" (""Id"");

                ALTER TABLE ""EmergencyCalls"" ADD CONSTRAINT ""FK_EmergencyCalls_Patients_PatientId""
                    FOREIGN KEY (""PatientId"") REFERENCES ""Patients"" (""Id"");

                ALTER TABLE ""Medications"" ADD CONSTRAINT ""FK_Medications_Patients_PatientId""
                    FOREIGN KEY (""PatientId"") REFERENCES ""Patients"" (""Id"") ON DELETE CASCADE;

                ALTER TABLE ""MedicationLogs"" ADD CONSTRAINT ""FK_MedicationLogs_Medications_MedicationId""
                    FOREIGN KEY (""MedicationId"") REFERENCES ""Medications"" (""Id"") ON DELETE CASCADE;

                ALTER TABLE ""Patients"" ADD CONSTRAINT ""FK_Patients_Clinics_ClinicId""
                    FOREIGN KEY (""ClinicId"") REFERENCES ""Clinics"" (""Id"");
            ");

            // ── 4. Add new columns ────────────────────────────────────────────────
            migrationBuilder.AddColumn<int>(
                name: "FailedLoginAttempts",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockoutUntil",
                table: "Users",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RefreshTokenExpiresAt",
                table: "Users",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RefreshTokenHash",
                table: "Users",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "FailedLoginAttempts",   table: "Users");
            migrationBuilder.DropColumn(name: "LockoutUntil",          table: "Users");
            migrationBuilder.DropColumn(name: "RefreshTokenExpiresAt", table: "Users");
            migrationBuilder.DropColumn(name: "RefreshTokenHash",      table: "Users");
            migrationBuilder.DropColumn(name: "IsAnonymous",           table: "EmergencyCalls");
            migrationBuilder.DropColumn(name: "Priority",              table: "EmergencyCalls");
            migrationBuilder.DropColumn(name: "Services",              table: "Clinics");
        }
    }
}
