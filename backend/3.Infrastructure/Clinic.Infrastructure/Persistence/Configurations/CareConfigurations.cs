using Clinic.Core.Features.Care.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Clinic.Infrastructure.Persistence.Configurations;

/// <summary>پیکربندی جدول‌های دامنهٔ کلینیک (بیمار، پزشک، خدمت، حضور، نوبت).</summary>
public sealed class CareConfigurations : IEntityTypeConfiguration<Patient>,
    IEntityTypeConfiguration<Doctor>,
    IEntityTypeConfiguration<Specialty>,
    IEntityTypeConfiguration<ClinicService>,
    IEntityTypeConfiguration<DoctorSchedule>,
    IEntityTypeConfiguration<ClinicAppointment>,
    IEntityTypeConfiguration<Encounter>,
    IEntityTypeConfiguration<Prescription>,
    IEntityTypeConfiguration<PrescriptionItem>,
    IEntityTypeConfiguration<QueueTicket>,
    IEntityTypeConfiguration<QueueEvent>,
    IEntityTypeConfiguration<ScheduleException>,
    IEntityTypeConfiguration<Invoice>,
    IEntityTypeConfiguration<InvoiceItem>,
    IEntityTypeConfiguration<Payment>,
    IEntityTypeConfiguration<Expense>,
    IEntityTypeConfiguration<SmsLog>,
    IEntityTypeConfiguration<PatientAllergy>,
    IEntityTypeConfiguration<PatientCondition>,
    IEntityTypeConfiguration<PatientFamilyHistory>,
    IEntityTypeConfiguration<PatientAttachment>,
    IEntityTypeConfiguration<DentalChartEntry>,
    IEntityTypeConfiguration<PregnancyRecord>,
    IEntityTypeConfiguration<PrenatalVisit>,
    IEntityTypeConfiguration<UltrasoundReport>,
    IEntityTypeConfiguration<WaitlistEntry>,
    IEntityTypeConfiguration<InventoryItem>,
    IEntityTypeConfiguration<DrugInteractionRule>
{    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        builder.ToTable("Patients");
        builder.HasKey(patient => patient.Id);
        builder.Property(patient => patient.FullName).HasMaxLength(Patient.FullNameMaxLength).IsRequired();
        builder.Property(patient => patient.Mobile).HasMaxLength(Patient.MobileLength).IsRequired();
        builder.Property(patient => patient.NationalCode).HasMaxLength(Patient.NationalCodeLength);
        builder.Property(patient => patient.Gender).HasMaxLength(10);
        builder.Property(patient => patient.Note).HasMaxLength(Patient.NoteMaxLength);
        builder.Property(patient => patient.CreditBalance).HasPrecision(18, 0);
        builder.Property(patient => patient.BloodType).HasMaxLength(3);
        builder.Property(patient => patient.EmergencyContact).HasMaxLength(120);

        /* ⚠️ موبایل یکتاست: دو پرونده برای یک شماره یعنی تاریخچهٔ بالینی دو نیم می‌شود. */
        builder.HasIndex(patient => patient.Mobile).IsUnique();
        builder.HasIndex(patient => patient.FullName);
    }

    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors");
        builder.HasKey(doctor => doctor.Id);
        builder.Property(doctor => doctor.FullName).HasMaxLength(Doctor.FullNameMaxLength).IsRequired();
        builder.Property(doctor => doctor.Specialty).HasMaxLength(30).IsRequired();
        builder.Property(doctor => doctor.Mobile).HasMaxLength(Patient.MobileLength);
        builder.Property(doctor => doctor.MedicalCode).HasMaxLength(30);
        builder.Property(doctor => doctor.VisitFee).HasPrecision(18, 0);
        builder.Property(doctor => doctor.Note).HasMaxLength(1000);

        builder.HasIndex(doctor => new { doctor.Specialty, doctor.IsActive });
        builder.HasIndex(doctor => doctor.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
    }

    public void Configure(EntityTypeBuilder<ClinicService> builder)
    {
        builder.ToTable("ClinicServices");
        builder.HasKey(service => service.Id);
        builder.Property(service => service.Name).HasMaxLength(ClinicService.NameMaxLength).IsRequired();
        builder.Property(service => service.Specialty).HasMaxLength(30);
        builder.Property(service => service.Price).HasPrecision(18, 0);
        builder.Property(service => service.DepositAmount).HasPrecision(18, 0);

        builder.HasIndex(service => new { service.Specialty, service.IsActive });
    }

    public void Configure(EntityTypeBuilder<DoctorSchedule> builder)
    {
        builder.ToTable("DoctorSchedules");
        builder.HasKey(schedule => schedule.Id);
        builder.Property(schedule => schedule.StartTime).HasColumnType("time(0)");
        builder.Property(schedule => schedule.EndTime).HasColumnType("time(0)");

        builder.HasOne<Doctor>()
            .WithMany()
            .HasForeignKey(schedule => schedule.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(schedule => new { schedule.DoctorId, schedule.DayOfWeek });
        builder.Property(schedule => schedule.ValidFrom).HasColumnType("date");
        builder.Property(schedule => schedule.ValidTo).HasColumnType("date");
    }

    public void Configure(EntityTypeBuilder<ScheduleException> builder)
    {
        builder.ToTable("ScheduleExceptions");
        builder.HasKey(exception => exception.Id);
        builder.Property(exception => exception.Type).HasMaxLength(10).IsRequired();
        builder.Property(exception => exception.Date).HasColumnType("date");
        builder.Property(exception => exception.StartTime).HasColumnType("time(0)");
        builder.Property(exception => exception.EndTime).HasColumnType("time(0)");
        builder.Property(exception => exception.Reason).HasMaxLength(200);

        builder.HasOne<Doctor>().WithMany().HasForeignKey(e => e.DoctorId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(exception => new { exception.DoctorId, exception.Date });
    }

    public void Configure(EntityTypeBuilder<ClinicAppointment> builder)
    {
        builder.ToTable("ClinicAppointments");
        builder.HasKey(appointment => appointment.Id);
        builder.Property(appointment => appointment.Status).HasMaxLength(20).IsRequired();
        builder.Property(appointment => appointment.Source).HasMaxLength(10).IsRequired();
        builder.Property(appointment => appointment.Fee).HasPrecision(18, 0);
        builder.Property(appointment => appointment.DepositAmount).HasPrecision(18, 0);
        builder.Property(appointment => appointment.PaidAmount).HasPrecision(18, 0);
        builder.Property(appointment => appointment.Note).HasMaxLength(1000);

        builder.HasOne<Doctor>()
            .WithMany()
            .HasForeignKey(appointment => appointment.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Patient>()
            .WithMany()
            .HasForeignKey(appointment => appointment.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        /* ظرفیت هر اسلات می‌تواند >۱ باشد، پس این ایندکس یکتا نیست؛ کنترل
           ظرفیت در سطح برنامه (شمارش نوبت‌های فعال روی همان شروع، داخل
           تراکنش) انجام می‌شود. */
        builder.HasIndex(appointment => new { appointment.DoctorId, appointment.StartAtUtc });
        builder.HasIndex(appointment => new { appointment.VisitDate, appointment.Status });
        builder.HasIndex(appointment => new { appointment.PatientId, appointment.StartAtUtc });
        builder.HasIndex(appointment => new { appointment.Status, appointment.ExpiresAt });
    }

    public void Configure(EntityTypeBuilder<Encounter> builder)
    {
        builder.ToTable("Encounters");
        builder.HasKey(encounter => encounter.Id);
        builder.Property(encounter => encounter.ChiefComplaint).HasMaxLength(Encounter.ComplaintMaxLength).IsRequired();
        builder.Property(encounter => encounter.Examination).HasMaxLength(Encounter.TextMaxLength);
        builder.Property(encounter => encounter.Diagnosis).HasMaxLength(Encounter.TextMaxLength);
        builder.Property(encounter => encounter.IcdCode).HasMaxLength(12);
        builder.Property(encounter => encounter.Plan).HasMaxLength(Encounter.TextMaxLength);
        builder.Property(encounter => encounter.BloodPressure).HasMaxLength(15);
        builder.Property(encounter => encounter.HeightCm).HasPrecision(5, 1);
        builder.Property(encounter => encounter.WeightKg).HasPrecision(5, 1);
        builder.Property(encounter => encounter.TemperatureC).HasPrecision(4, 1);

        builder.HasOne<Patient>().WithMany().HasForeignKey(e => e.PatientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(e => e.DoctorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(encounter => new { encounter.PatientId, encounter.CreatedAt });
    }

    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("Prescriptions");
        builder.HasKey(prescription => prescription.Id);
        builder.Property(prescription => prescription.Notes).HasMaxLength(1000);

        builder.HasOne<Encounter>().WithMany().HasForeignKey(p => p.EncounterId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(p => p.DoctorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(prescription => prescription.Items)
            .WithOne()
            .HasForeignKey(item => item.PrescriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(prescription => prescription.EncounterId);
    }

    public void Configure(EntityTypeBuilder<PrescriptionItem> builder)
    {
        builder.ToTable("PrescriptionItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.DrugName).HasMaxLength(120).IsRequired();
        builder.Property(item => item.Dose).HasMaxLength(60);
        builder.Property(item => item.Frequency).HasMaxLength(60);
        builder.Property(item => item.Instructions).HasMaxLength(300);
    }

    public void Configure(EntityTypeBuilder<QueueTicket> builder)
    {
        builder.ToTable("QueueTickets");
        builder.HasKey(ticket => ticket.Id);
        builder.Property(ticket => ticket.Status).HasMaxLength(20).IsRequired();
        builder.Property(ticket => ticket.Source).HasMaxLength(10).IsRequired();

        builder.HasOne<Doctor>().WithMany().HasForeignKey(t => t.DoctorId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Patient>().WithMany().HasForeignKey(t => t.PatientId).OnDelete(DeleteBehavior.Restrict);

        /* شمارهٔ صف در یک روز برای یک پزشک یکتاست. */
        builder.HasIndex(ticket => new { ticket.DoctorId, ticket.ServiceDate, ticket.QueueNumber }).IsUnique();
        builder.HasIndex(ticket => new { ticket.DoctorId, ticket.ServiceDate, ticket.Status });
    }

    public void Configure(EntityTypeBuilder<QueueEvent> builder)
    {
        builder.ToTable("QueueEvents");
        builder.HasKey(ticketEvent => ticketEvent.Id);
        builder.Property(ticketEvent => ticketEvent.FromStatus).HasMaxLength(20);
        builder.Property(ticketEvent => ticketEvent.ToStatus).HasMaxLength(20).IsRequired();
        builder.Property(ticketEvent => ticketEvent.Note).HasMaxLength(300);

        builder.HasOne<QueueTicket>().WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(ticketEvent => ticketEvent.TicketId);
    }

    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(invoice => invoice.Id);
        builder.Property(invoice => invoice.Number).HasMaxLength(30).IsRequired();
        builder.Property(invoice => invoice.Status).HasMaxLength(20).IsRequired();
        builder.Property(invoice => invoice.Subtotal).HasPrecision(18, 0);
        builder.Property(invoice => invoice.Discount).HasPrecision(18, 0);
        builder.Property(invoice => invoice.Total).HasPrecision(18, 0);
        builder.Property(invoice => invoice.PaidAmount).HasPrecision(18, 0);
        builder.Property(invoice => invoice.Note).HasMaxLength(1000);

        builder.HasOne<Patient>().WithMany().HasForeignKey(i => i.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(invoice => invoice.Items).WithOne().HasForeignKey(i => i.InvoiceId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(invoice => invoice.Number).IsUnique();
        builder.HasIndex(invoice => new { invoice.PatientId, invoice.IssuedAt });
    }

    public void Configure(EntityTypeBuilder<InvoiceItem> builder)
    {
        builder.ToTable("InvoiceItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Description).HasMaxLength(200).IsRequired();
        builder.Property(item => item.UnitPrice).HasPrecision(18, 0);
        builder.Property(item => item.LineTotal).HasPrecision(18, 0);
    }

    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(payment => payment.Id);
        builder.Property(payment => payment.Method).HasMaxLength(10).IsRequired();
        builder.Property(payment => payment.Status).HasMaxLength(12).IsRequired();
        builder.Property(payment => payment.Amount).HasPrecision(18, 0);
        builder.Property(payment => payment.RefundedAmount).HasPrecision(18, 0);
        builder.Property(payment => payment.GatewayAuthority).HasMaxLength(100);
        builder.Property(payment => payment.GatewayRefId).HasMaxLength(100);

        builder.HasOne<Patient>().WithMany().HasForeignKey(p => p.PatientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(payment => new { payment.PatientId, payment.PaidAt });
        builder.HasIndex(payment => payment.Status);
    }

    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable("Expenses");
        builder.HasKey(expense => expense.Id);
        builder.Property(expense => expense.Category).HasMaxLength(60).IsRequired();
        builder.Property(expense => expense.Amount).HasPrecision(18, 0);
        builder.Property(expense => expense.Description).HasMaxLength(500);

        builder.HasIndex(expense => new { expense.SpentAt, expense.Category });
    }

    public void Configure(EntityTypeBuilder<SmsLog> builder)
    {
        builder.ToTable("SmsLogs");
        builder.HasKey(log => log.Id);
        builder.Property(log => log.Mobile).HasMaxLength(15).IsRequired();
        builder.Property(log => log.Kind).HasMaxLength(20).IsRequired();
        builder.Property(log => log.Status).HasMaxLength(12).IsRequired();
        builder.Property(log => log.ProviderMessageId).HasMaxLength(100);
        builder.Property(log => log.Body).HasMaxLength(1000);

        builder.HasIndex(log => new { log.AppointmentId, log.Kind });
        builder.HasIndex(log => log.CreatedAt);
    }

    public void Configure(EntityTypeBuilder<PatientAllergy> builder)
    {
        builder.ToTable("PatientAllergies");
        builder.HasKey(allergy => allergy.Id);
        builder.Property(allergy => allergy.Substance).HasMaxLength(PatientAllergy.SubstanceMaxLength).IsRequired();
        builder.Property(allergy => allergy.Severity).HasMaxLength(10).IsRequired();
        builder.Property(allergy => allergy.Note).HasMaxLength(PatientAllergy.NoteMaxLength);

        builder.HasOne<Patient>().WithMany().HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(allergy => allergy.PatientId);
    }

    public void Configure(EntityTypeBuilder<PatientCondition> builder)
    {
        builder.ToTable("PatientConditions");
        builder.HasKey(condition => condition.Id);
        builder.Property(condition => condition.Name).HasMaxLength(PatientCondition.NameMaxLength).IsRequired();
        builder.Property(condition => condition.Note).HasMaxLength(PatientCondition.NoteMaxLength);
        builder.Property(condition => condition.SinceDate).HasColumnType("date");

        builder.HasOne<Patient>().WithMany().HasForeignKey(c => c.PatientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(condition => new { condition.PatientId, condition.IsActive });
    }

    public void Configure(EntityTypeBuilder<PatientFamilyHistory> builder)
    {
        builder.ToTable("PatientFamilyHistories");
        builder.HasKey(history => history.Id);
        builder.Property(history => history.Relation).HasMaxLength(PatientFamilyHistory.RelationMaxLength).IsRequired();
        builder.Property(history => history.Condition).HasMaxLength(PatientFamilyHistory.ConditionMaxLength).IsRequired();

        builder.HasOne<Patient>().WithMany().HasForeignKey(h => h.PatientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(history => history.PatientId);
    }

    public void Configure(EntityTypeBuilder<PatientAttachment> builder)
    {
        builder.ToTable("PatientAttachments");
        builder.HasKey(attachment => attachment.Id);
        builder.Property(attachment => attachment.Kind).HasMaxLength(20).IsRequired();
        builder.Property(attachment => attachment.Title).HasMaxLength(PatientAttachment.TitleMaxLength);

        builder.HasOne<Patient>().WithMany().HasForeignKey(a => a.PatientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(attachment => new { attachment.PatientId, attachment.Kind });
    }

    public void Configure(EntityTypeBuilder<DentalChartEntry> builder)
    {
        builder.ToTable("DentalChartEntries");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Finding).HasMaxLength(20).IsRequired();
        builder.Property(entry => entry.Surface).HasMaxLength(6);
        builder.Property(entry => entry.Note).HasMaxLength(DentalChartEntry.NoteMaxLength);

        builder.HasOne<Encounter>().WithMany().HasForeignKey(e => e.EncounterId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(entry => new { entry.EncounterId, entry.ToothNumber });
    }

    public void Configure(EntityTypeBuilder<PregnancyRecord> builder)
    {
        builder.ToTable("PregnancyRecords");
        builder.HasKey(record => record.Id);
        builder.Property(record => record.Status).HasMaxLength(12).IsRequired();
        builder.Property(record => record.Note).HasMaxLength(PregnancyRecord.NoteMaxLength);
        builder.Property(record => record.LmpDate).HasColumnType("date");
        builder.Property(record => record.Edd).HasColumnType("date");

        builder.HasOne<Patient>().WithMany().HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(r => r.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(record => new { record.PatientId, record.Status });
    }

    public void Configure(EntityTypeBuilder<PrenatalVisit> builder)
    {
        builder.ToTable("PrenatalVisits");
        builder.HasKey(visit => visit.Id);
        builder.Property(visit => visit.Note).HasMaxLength(PrenatalVisit.NoteMaxLength);
        builder.Property(visit => visit.VisitDate).HasColumnType("date");
        builder.Property(visit => visit.FundalHeightCm).HasPrecision(5, 1);

        builder.HasOne<PregnancyRecord>().WithMany().HasForeignKey(v => v.PregnancyId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(visit => new { visit.PregnancyId, visit.VisitDate });
    }

    public void Configure(EntityTypeBuilder<UltrasoundReport> builder)
    {
        builder.ToTable("UltrasoundReports");
        builder.HasKey(report => report.Id);
        builder.Property(report => report.Region).HasMaxLength(UltrasoundReport.RegionMaxLength).IsRequired();
        builder.Property(report => report.Findings).HasMaxLength(UltrasoundReport.TextMaxLength).IsRequired();
        builder.Property(report => report.Impression).HasMaxLength(UltrasoundReport.TextMaxLength);

        // فقط یک مسیر cascade از Patient به این جدول مجاز است (قید SQL Server).
        // PatientId مسیر cascade اصلی است؛ پیوند اختیاری به Encounter باید NoAction
        // باشد وگرنه مسیر دوم (Patient → Encounter → UltrasoundReports) ساخته می‌شود.
        builder.HasOne<Patient>().WithMany().HasForeignKey(r => r.PatientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Encounter>().WithMany().HasForeignKey(r => r.EncounterId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(report => new { report.PatientId, report.ExaminedAt });
    }

    public void Configure(EntityTypeBuilder<Specialty> builder)
    {
        builder.ToTable("Specialties");
        builder.HasKey(specialty => specialty.Id);
        builder.Property(specialty => specialty.Key).HasMaxLength(Specialty.KeyMaxLength).IsRequired();
        builder.Property(specialty => specialty.Title).HasMaxLength(Specialty.TitleMaxLength).IsRequired();
        builder.Property(specialty => specialty.Icon).HasMaxLength(50);
        builder.HasIndex(specialty => specialty.Key).IsUnique();
        builder.HasIndex(specialty => new { specialty.IsActive, specialty.SortOrder });
    }

    public void Configure(EntityTypeBuilder<WaitlistEntry> builder)
    {
        builder.ToTable("WaitlistEntries");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Note).HasMaxLength(500);
        builder.Property(entry => entry.PreferredDateUtc).HasColumnType("date");
        builder.Property(entry => entry.Status).HasMaxLength(20).IsRequired();

        builder.HasOne<Patient>().WithMany().HasForeignKey(entry => entry.PatientId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Doctor>().WithMany().HasForeignKey(entry => entry.DoctorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => new { entry.DoctorId, entry.Status });
        builder.HasIndex(entry => new { entry.PatientId, entry.PreferredDateUtc });
    }

    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable("InventoryItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Name).HasMaxLength(InventoryItem.NameMaxLength).IsRequired();
        builder.Property(item => item.Unit).HasMaxLength(InventoryItem.UnitMaxLength).IsRequired();
        builder.Property(item => item.Category).HasMaxLength(20).IsRequired();
        builder.Property(item => item.Quantity).HasPrecision(12, 2);
        builder.Property(item => item.ReorderLevel).HasPrecision(12, 2);
        builder.HasIndex(item => new { item.IsActive, item.Category });
    }

    public void Configure(EntityTypeBuilder<DrugInteractionRule> builder)
    {
        builder.ToTable("DrugInteractionRules");
        builder.HasKey(rule => rule.Id);
        builder.Property(rule => rule.DrugA).HasMaxLength(DrugInteractionRule.NameMaxLength).IsRequired();
        builder.Property(rule => rule.DrugB).HasMaxLength(DrugInteractionRule.NameMaxLength).IsRequired();
        builder.Property(rule => rule.Severity).HasMaxLength(20).IsRequired();
        builder.Property(rule => rule.Description).HasMaxLength(500);
        builder.HasIndex(rule => new { rule.DrugA, rule.DrugB });
    }
}
