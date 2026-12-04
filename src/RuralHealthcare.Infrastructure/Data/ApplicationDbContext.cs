using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using RuralHealthcare.Core.Entities;
using System.Text.Json;

namespace RuralHealthcare.Infrastructure.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<MedicationLog> MedicationLogs => Set<MedicationLog>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<EmergencyCall> EmergencyCalls => Set<EmergencyCall>();
    public DbSet<User> Users => Set<User>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<MedicationStockForecast> StockForecasts => Set<MedicationStockForecast>();
    public DbSet<NotificationQueue> NotificationQueue => Set<NotificationQueue>();
    public DbSet<CommunityHealthWorker> CommunityHealthWorkers => Set<CommunityHealthWorker>();
    public DbSet<CommunityHealthWorkerVisit> CommunityHealthWorkerVisits => Set<CommunityHealthWorkerVisit>();
    public DbSet<VitalSign> VitalSigns => Set<VitalSign>();
    public DbSet<Referral> Referrals => Set<Referral>();
    public DbSet<PregnancyRecord> PregnancyRecords => Set<PregnancyRecord>();
    public DbSet<AntenatalVisit> AntenatalVisits => Set<AntenatalVisit>();
    public DbSet<ClinicQueueEntry> ClinicQueue => Set<ClinicQueueEntry>();
    public DbSet<MedicationAdherenceAlert> MedicationAdherenceAlerts => Set<MedicationAdherenceAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Patient>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.IdNumber).IsUnique();
            entity.HasIndex(e => e.PhoneNumber);
            entity.Property(e => e.ChronicConditions).HasColumnType("jsonb");
            entity.Property(e => e.Allergies).HasColumnType("jsonb");
            entity.HasOne(e => e.Clinic)
                  .WithMany(c => c.Patients)
                  .HasForeignKey(e => e.ClinicId);
            entity.HasIndex(e => e.ClinicId);
        });

        modelBuilder.Entity<Medication>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Patient).WithMany(p => p.Medications).HasForeignKey(e => e.PatientId);
            entity.Property(e => e.ReminderTimes).HasColumnType("jsonb");
        });

        modelBuilder.Entity<MedicationLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Medication).WithMany(m => m.Logs).HasForeignKey(e => e.MedicationId);
            entity.HasIndex(e => new { e.MedicationId, e.ScheduledTime });
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Patient).WithMany(p => p.Appointments).HasForeignKey(e => e.PatientId);
            entity.HasOne(e => e.Clinic).WithMany(c => c.Appointments).HasForeignKey(e => e.ClinicId);
            entity.HasIndex(e => e.ScheduledDateTime);
        });

        modelBuilder.Entity<EmergencyCall>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Patient)
                .WithMany(p => p.EmergencyCalls)
                .HasForeignKey(e => e.PatientId)
                .IsRequired(false); // Allow anonymous emergency calls
            entity.HasIndex(e => e.CallTime);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.CallerPhone);
        });

        modelBuilder.Entity<Clinic>(entity =>
        {
            var converter = new ValueConverter<List<string>, string>(
                v => v == null ? string.Empty : string.Join("||", v),
                v => string.IsNullOrEmpty(v) ? new List<string>() : v.Split("||", StringSplitOptions.RemoveEmptyEntries).ToList()
            );
            
            entity.Property(e => e.AvailableMedications)
                  .HasConversion(converter)
                  .HasColumnType("text");

            // Configure Services property with the same converter
            entity.Property(e => e.Services)
                  .HasConversion(converter)
                  .HasColumnType("text");

            var stockConverter = new ValueConverter<List<ClinicMedicationItem>, string>(
                v => ClinicStockConverterUtil.Serialize(v),
                v => ClinicStockConverterUtil.Deserialize(v)
            );

            entity.Property(e => e.MedicationStock)
                  .HasConversion(stockConverter)
                  .HasColumnType("text");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.ExpiresAt);
            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CommunityHealthWorker>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId);
            entity.HasOne(e => e.Clinic).WithMany().HasForeignKey(e => e.ClinicId).IsRequired(false);
        });

        modelBuilder.Entity<CommunityHealthWorkerVisit>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.HealthWorker).WithMany(h => h.Visits).HasForeignKey(e => e.HealthWorkerId);
            entity.HasOne(e => e.Patient).WithMany().HasForeignKey(e => e.PatientId);
            entity.HasIndex(e => new { e.HealthWorkerId, e.VisitDate });
        });

        modelBuilder.Entity<VitalSign>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Patient).WithMany(p => p.VitalSigns).HasForeignKey(e => e.PatientId);
            entity.HasIndex(e => new { e.PatientId, e.RecordedAt });
        });

        modelBuilder.Entity<Referral>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Patient).WithMany(p => p.Referrals).HasForeignKey(e => e.PatientId);
            entity.HasOne(e => e.FromClinic).WithMany().HasForeignKey(e => e.FromClinicId).IsRequired(false);
            entity.HasOne(e => e.ToClinic).WithMany().HasForeignKey(e => e.ToClinicId).IsRequired(false);
            entity.HasIndex(e => e.PatientId);
        });

        modelBuilder.Entity<PregnancyRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Patient).WithMany(p => p.PregnancyRecords).HasForeignKey(e => e.PatientId);
        });

        modelBuilder.Entity<AntenatalVisit>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Pregnancy).WithMany(p => p.AntenatalVisits).HasForeignKey(e => e.PregnancyId);
        });

        modelBuilder.Entity<ClinicQueueEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Clinic).WithMany(c => c.QueueEntries).HasForeignKey(e => e.ClinicId);
            entity.HasOne(e => e.Patient).WithMany().HasForeignKey(e => e.PatientId);
            entity.HasOne(e => e.Appointment).WithMany().HasForeignKey(e => e.AppointmentId).IsRequired(false);
            entity.HasIndex(e => new { e.ClinicId, e.CheckedInAt });
        });

        modelBuilder.Entity<MedicationAdherenceAlert>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Patient).WithMany().HasForeignKey(e => e.PatientId);
            entity.HasOne(e => e.Medication).WithMany().HasForeignKey(e => e.MedicationId);
            entity.HasIndex(e => new { e.PatientId, e.CreatedAt });
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => new { e.ResourceType, e.ResourceId });
            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<MedicationStockForecast>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.ClinicId, e.MedicationName, e.ForecastGeneratedAt });
            entity.HasOne(e => e.Clinic)
                  .WithMany(c => c.StockForecasts)
                  .HasForeignKey(e => e.ClinicId);
        });

        modelBuilder.Entity<NotificationQueue>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.Status, e.ScheduledFor });
            entity.HasOne(e => e.Patient)
                  .WithMany()
                  .HasForeignKey(e => e.PatientId)
                  .IsRequired(false);
        });
    }
}

static class ClinicStockConverterUtil
{
    public static string Serialize(List<ClinicMedicationItem> v)
        => v == null ? string.Empty : string.Join("||", v.Select(i => ($"{i.Name}::{i.Category}::{(i.InStock ? 1 : 0)}::{i.Quantity}::{i.LowThreshold}")));

    public static List<ClinicMedicationItem> Deserialize(string v)
        => string.IsNullOrEmpty(v)
            ? new List<ClinicMedicationItem>()
            : v.Split("||", StringSplitOptions.RemoveEmptyEntries)
                .Select(s => {
                    var parts = s.Split("::", StringSplitOptions.None);
                    var name = parts.Length > 0 ? parts[0] : string.Empty;
                    var category = parts.Length > 1 ? parts[1] : string.Empty;
                    var flag = parts.Length > 2 && parts[2] == "1";
                    var qty = parts.Length > 3 ? (int.TryParse(parts[3], out var q) ? q : 0) : 0;
                    var thr = parts.Length > 4 ? (int.TryParse(parts[4], out var t) ? t : 0) : 0;
                    return new ClinicMedicationItem { Name = name, Category = category, InStock = flag, Quantity = qty, LowThreshold = thr };
                })
                .ToList();
}
