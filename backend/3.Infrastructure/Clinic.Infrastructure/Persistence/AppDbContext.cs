using Clinic.Core.Common;
using Clinic.Core.Common.Entities;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Files.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Persistence;

/// <summary>
/// DbContext برنامه — تنها نقطهٔ تماس با دیتابیس.
///
/// <para>
/// جدول‌ها: احراز هویت (کاربر/نقش/توکن/کد یک‌بارمصرف)، دامنهٔ کلینیک
/// (بیمار/پزشک/خدمت/حضور/نوبت)، فایل و لاگ حسابرسی.
/// </para>
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // ---------- احراز هویت ----------
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<SensitiveChangeRequest> SensitiveChangeRequests => Set<SensitiveChangeRequest>();

    // ---------- کلینیک ----------
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<ScheduleException> ScheduleExceptions => Set<ScheduleException>();
    public DbSet<ClinicAppointment> ClinicAppointments => Set<ClinicAppointment>();
    public DbSet<Encounter> Encounters => Set<Encounter>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<QueueTicket> QueueTickets => Set<QueueTicket>();
    public DbSet<QueueEvent> QueueEvents => Set<QueueEvent>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<SmsLog> SmsLogs => Set<SmsLog>();
    public DbSet<PatientAllergy> PatientAllergies => Set<PatientAllergy>();
    public DbSet<PatientCondition> PatientConditions => Set<PatientCondition>();
    public DbSet<PatientFamilyHistory> PatientFamilyHistories => Set<PatientFamilyHistory>();
    public DbSet<PatientAttachment> PatientAttachments => Set<PatientAttachment>();
    public DbSet<DentalChartEntry> DentalChartEntries => Set<DentalChartEntry>();
    public DbSet<PregnancyRecord> PregnancyRecords => Set<PregnancyRecord>();
    public DbSet<PrenatalVisit> PrenatalVisits => Set<PrenatalVisit>();
    public DbSet<UltrasoundReport> UltrasoundReports => Set<UltrasoundReport>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<DrugInteractionRule> DrugInteractionRules => Set<DrugInteractionRule>();

    // ---------- عمومی ----------
    public DbSet<MediaFile> MediaFiles => Set<MediaFile>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // همهٔ IEntityTypeConfigurationها در این اسمبلی خودکار اعمال می‌شوند.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        StampTimestamps();
        return base.SaveChanges();
    }

    /// <summary>
    /// زمان ویرایش را برای موجودیت‌های تغییریافته پر می‌کند.
    /// ⚠️ زمان همیشه UTC است؛ تبدیل به وقت محلی کار لایهٔ نمایش است.
    /// </summary>
    private void StampTimestamps()
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = now;
        }
    }
}
