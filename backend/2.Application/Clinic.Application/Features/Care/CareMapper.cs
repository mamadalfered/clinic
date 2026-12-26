using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Features.Care.Entities;

namespace Clinic.Application.Features.Care;

/// <summary>نگاشت موجودیت‌های کلینیک به DTO — تنها جای تبدیل.</summary>
public static class CareMapper
{
    public static PatientDto ToDto(Patient patient) => new()
    {
        Id = patient.Id,
        FullName = patient.FullName,
        Mobile = patient.Mobile,
        NationalCode = patient.NationalCode,
        BirthDate = patient.BirthDate,
        Gender = patient.Gender,
        UserId = patient.UserId,
        Note = patient.Note,
        CreditBalance = patient.CreditBalance,
        BloodType = patient.BloodType,
        EmergencyContact = patient.EmergencyContact,
        CreatedAt = patient.CreatedAt,
    };

    public static DoctorDto ToDto(Doctor doctor) => new()
    {
        Id = doctor.Id,
        UserId = doctor.UserId,
        FullName = doctor.FullName,
        Specialty = doctor.Specialty,
        Mobile = doctor.Mobile,
        MedicalCode = doctor.MedicalCode,
        VisitFee = doctor.VisitFee,
        IsActive = doctor.IsActive,
        Note = doctor.Note,
    };

    public static ClinicServiceDto ToDto(ClinicService service) => new()
    {
        Id = service.Id,
        Name = service.Name,
        Specialty = service.Specialty,
        DurationMinutes = service.DurationMinutes,
        Price = service.Price,
        DepositAmount = service.DepositAmount,
        IsActive = service.IsActive,
    };

    public static ScheduleSlotDto ToDto(DoctorSchedule schedule) => new()
    {
        DayOfWeek = schedule.DayOfWeek,
        DayName = CareWeekdays.Names.TryGetValue(schedule.DayOfWeek, out var name) ? name : string.Empty,
        StartTime = schedule.StartTime.ToString("HH:mm"),
        EndTime = schedule.EndTime.ToString("HH:mm"),
        SlotMinutes = schedule.SlotMinutes,
        CapacityPerSlot = schedule.CapacityPerSlot,
        IsPublished = schedule.IsPublished,
        ValidFrom = schedule.ValidFrom?.ToString("yyyy-MM-dd"),
        ValidTo = schedule.ValidTo?.ToString("yyyy-MM-dd"),
    };

    public static ScheduleExceptionDto ToDto(ScheduleException exception) => new()
    {
        Id = exception.Id,
        Date = exception.Date.ToString("yyyy-MM-dd"),
        Type = exception.Type,
        StartTime = exception.StartTime?.ToString("HH:mm"),
        EndTime = exception.EndTime?.ToString("HH:mm"),
        Reason = exception.Reason,
    };

    public static AppointmentDto ToDto(ClinicAppointment appointment, Doctor doctor, Patient patient,
        ClinicService? service) => new()
    {
        Id = appointment.Id,
        DoctorId = appointment.DoctorId,
        DoctorName = doctor.FullName,
        DoctorSpecialty = doctor.Specialty,
        PatientId = appointment.PatientId,
        PatientName = patient.FullName,
        PatientMobile = patient.Mobile,
        ServiceId = appointment.ServiceId,
        ServiceName = service?.Name,
        StartAtUtc = appointment.StartAtUtc,
        EndAtUtc = appointment.EndAtUtc,
        VisitDate = appointment.VisitDate,
        Status = appointment.Status,
        Source = appointment.Source,
        Fee = appointment.Fee,
        DepositAmount = appointment.DepositAmount,
        PaidAmount = appointment.PaidAmount,
        ExpiresAt = appointment.ExpiresAt,
        Note = appointment.Note,
        CreatedAt = appointment.CreatedAt,
    };

    public static EncounterDto ToDto(Encounter encounter, string doctorName) => new()
    {
        Id = encounter.Id,
        PatientId = encounter.PatientId,
        DoctorId = encounter.DoctorId,
        DoctorName = doctorName,
        AppointmentId = encounter.AppointmentId,
        ChiefComplaint = encounter.ChiefComplaint,
        HeightCm = encounter.HeightCm,
        WeightKg = encounter.WeightKg,
        BloodPressure = encounter.BloodPressure,
        TemperatureC = encounter.TemperatureC,
        Pulse = encounter.Pulse,
        Examination = encounter.Examination,
        Diagnosis = encounter.Diagnosis,
        IcdCode = encounter.IcdCode,
        Plan = encounter.Plan,
        FollowUpDate = encounter.FollowUpDate,
        CreatedAt = encounter.CreatedAt,
    };

    public static PrescriptionDto ToDto(Prescription prescription) => new()
    {
        Id = prescription.Id,
        EncounterId = prescription.EncounterId,
        DoctorId = prescription.DoctorId,
        Notes = prescription.Notes,
        IssuedAt = prescription.IssuedAt,
        Items = prescription.Items.Select(item => new PrescriptionItemDto
        {
            Id = item.Id,
            DrugName = item.DrugName,
            Dose = item.Dose,
            Frequency = item.Frequency,
            DurationDays = item.DurationDays,
            Instructions = item.Instructions,
            RefillsAllowed = item.RefillsAllowed,
            RefillsUsed = item.RefillsUsed,
            CanRefill = item.CanRefill,
        }).ToList(),
    };

    public static QueueTicketDto ToDto(QueueTicket ticket, string patientName) => new()    {
        Id = ticket.Id,
        DoctorId = ticket.DoctorId,
        PatientId = ticket.PatientId,
        PatientName = patientName,
        AppointmentId = ticket.AppointmentId,
        QueueNumber = ticket.QueueNumber,
        Status = ticket.Status,
        Source = ticket.Source,
        IsArrived = ticket.IsArrived,
        DeferCount = ticket.DeferCount,
        PredictedMinutes = ticket.PredictedMinutes,
        ActualMinutes = ticket.ActualMinutes,
        StartedAtUtc = ticket.StartedAtUtc,
        ServiceDate = ticket.ServiceDate,
    };

    public static InvoiceDto ToDto(Invoice invoice) => new()
    {
        Id = invoice.Id,
        Number = invoice.Number,
        PatientId = invoice.PatientId,
        AppointmentId = invoice.AppointmentId,
        Subtotal = invoice.Subtotal,
        Discount = invoice.Discount,
        Total = invoice.Total,
        PaidAmount = invoice.PaidAmount,
        Remaining = invoice.Remaining,
        Status = invoice.Status,
        IssuedAt = invoice.IssuedAt,
        Items = invoice.Items.Select(item => new InvoiceItemDto
        {
            Description = item.Description,
            Qty = item.Qty,
            UnitPrice = item.UnitPrice,
            LineTotal = item.LineTotal,
        }).ToList(),
    };

    public static PaymentDto ToDto(Payment payment) => new()
    {
        Id = payment.Id,
        PatientId = payment.PatientId,
        InvoiceId = payment.InvoiceId,
        AppointmentId = payment.AppointmentId,
        Amount = payment.Amount,
        Method = payment.Method,
        Status = payment.Status,
        IsDeposit = payment.IsDeposit,
        PaidAt = payment.PaidAt,
    };

    public static ExpenseDto ToDto(Expense expense) => new()
    {
        Id = expense.Id,
        Category = expense.Category,
        Amount = expense.Amount,
        Description = expense.Description,
        SpentAt = expense.SpentAt,
    };

    public static SmsLogDto ToDto(SmsLog log) => new()
    {
        Id = log.Id,
        Mobile = log.Mobile,
        Kind = log.Kind,
        Status = log.Status,
        CreatedAt = log.CreatedAt,
    };

    public static PatientAllergyDto ToDto(PatientAllergy allergy) => new()
    {
        Id = allergy.Id,
        Substance = allergy.Substance,
        Severity = allergy.Severity,
        Note = allergy.Note,
        CreatedAt = allergy.CreatedAt,
    };

    public static PatientConditionDto ToDto(PatientCondition condition) => new()
    {
        Id = condition.Id,
        Name = condition.Name,
        SinceDate = condition.SinceDate,
        IsActive = condition.IsActive,
        Note = condition.Note,
    };

    public static PatientFamilyHistoryDto ToDto(PatientFamilyHistory history) => new()
    {
        Id = history.Id,
        Relation = history.Relation,
        Condition = history.Condition,
    };

    public static PatientAttachmentDto ToDto(PatientAttachment attachment) => new()
    {
        Id = attachment.Id,
        MediaFileId = attachment.MediaFileId,
        EncounterId = attachment.EncounterId,
        Kind = attachment.Kind,
        Title = attachment.Title,
        CreatedAt = attachment.CreatedAt,
    };

    public static DentalEntryDto ToDto(DentalChartEntry entry) => new()
    {
        Id = entry.Id,
        ToothNumber = entry.ToothNumber,
        Finding = entry.Finding,
        Surface = entry.Surface,
        Note = entry.Note,
    };

    public static PrenatalVisitDto ToDto(PrenatalVisit visit) => new()
    {
        Id = visit.Id,
        VisitDate = visit.VisitDate,
        GestationalWeek = visit.GestationalWeek,
        FundalHeightCm = visit.FundalHeightCm,
        FetalHeartBpm = visit.FetalHeartBpm,
        Note = visit.Note,
    };

    public static PregnancyDto ToDto(PregnancyRecord record, IReadOnlyList<PrenatalVisitDto>? visits = null) => new()
    {
        Id = record.Id,
        PatientId = record.PatientId,
        DoctorId = record.DoctorId,
        LmpDate = record.LmpDate,
        Edd = record.Edd,
        Status = record.Status,
        Note = record.Note,
        Visits = visits ?? Array.Empty<PrenatalVisitDto>(),
    };

    public static UltrasoundDto ToDto(UltrasoundReport report) => new()
    {
        Id = report.Id,
        EncounterId = report.EncounterId,
        Region = report.Region,
        Findings = report.Findings,
        Impression = report.Impression,
        ExaminedAt = report.ExaminedAt,
    };

    public static SpecialtyDto ToDto(Specialty specialty) => new()
    {
        Id = specialty.Id,
        Key = specialty.Key,
        Title = specialty.Title,
        Icon = specialty.Icon,
        SortOrder = specialty.SortOrder,
        IsActive = specialty.IsActive,
    };

    public static WaitlistEntryDto ToDto(WaitlistEntry entry, string patientName = "", string doctorName = "") => new()
    {
        Id = entry.Id,
        PatientId = entry.PatientId,
        PatientName = patientName,
        DoctorId = entry.DoctorId,
        DoctorName = doctorName,
        PreferredDateUtc = entry.PreferredDateUtc,
        Status = entry.Status,
        Note = entry.Note,
        CreatedAt = entry.CreatedAt,
    };

    public static InventoryItemDto ToDto(InventoryItem item) => new()
    {
        Id = item.Id,
        Name = item.Name,
        Category = item.Category,
        Unit = item.Unit,
        Quantity = item.Quantity,
        ReorderLevel = item.ReorderLevel,
        IsLow = item.IsLow,
        IsActive = item.IsActive,
        Note = item.Note,
    };
}
