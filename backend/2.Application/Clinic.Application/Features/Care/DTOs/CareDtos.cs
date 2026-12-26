namespace Clinic.Application.Features.Care.DTOs;

/// <summary>نمای بیمار. <c>UserId</c> یعنی بیمار حساب ورود دارد.</summary>
public sealed class PatientDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? NationalCode { get; set; }
    public DateTime? BirthDate { get; set; }
    public string? Gender { get; set; }
    public Guid? UserId { get; set; }
    public string? Note { get; set; }
    public decimal CreditBalance { get; set; }
    public string? BloodType { get; set; }
    public string? EmergencyContact { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>فهرست صفحه‌بندی‌شدهٔ بیماران.</summary>
public sealed class PatientListDto
{
    public IReadOnlyList<PatientDto> Items { get; set; } = Array.Empty<PatientDto>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

/// <summary>ثبت/ویرایش بیمار توسط منشی. قواعد در دامنه.</summary>
public sealed class PatientRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? NationalCode { get; set; }
    public DateTime? BirthDate { get; set; }
    public string? Gender { get; set; }
    public string? Note { get; set; }
}

public sealed class DoctorDto
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public string? MedicalCode { get; set; }
    public decimal VisitFee { get; set; }
    public bool IsActive { get; set; }
    public string? Note { get; set; }
}

public sealed class DoctorRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public string? MedicalCode { get; set; }
    public decimal VisitFee { get; set; }
    public string? Note { get; set; }
}

public sealed class ClinicServiceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Specialty { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public decimal DepositAmount { get; set; }
    public bool IsActive { get; set; }
}

public sealed class ClinicServiceRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Specialty { get; set; }
    public int DurationMinutes { get; set; } = 15;
    public decimal Price { get; set; }
    public decimal DepositAmount { get; set; }
}

/// <summary>یک بازهٔ حضور هفتگی؛ ساعت‌ها رشتهٔ HH:mm هستند (ساعت محلی کلینیک).</summary>
public sealed class ScheduleSlotDto
{
    public int DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public int SlotMinutes { get; set; }
    public int CapacityPerSlot { get; set; } = 1;
    public bool IsPublished { get; set; } = true;
    public string? ValidFrom { get; set; }
    public string? ValidTo { get; set; }
}

public sealed class ScheduleSlotRequest
{
    public int DayOfWeek { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public int SlotMinutes { get; set; } = 15;
    public int CapacityPerSlot { get; set; } = 1;
    public bool IsPublished { get; set; } = true;
    public string? ValidFrom { get; set; }
    public string? ValidTo { get; set; }
}

/// <summary>جایگزینی کامل برنامهٔ هفتگی پزشک.</summary>
public sealed class SetScheduleRequest
{
    public List<ScheduleSlotRequest> Slots { get; set; } = new();
}

public sealed class ScheduleExceptionDto
{
    public Guid Id { get; set; }
    public string Date { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public string? Reason { get; set; }
}

public sealed class ScheduleExceptionRequest
{
    public string Date { get; set; } = string.Empty; // YYYY-MM-DD
    public string Type { get; set; } = "leave";
    public string? StartTime { get; set; }
    public string? EndTime { get; set; }
    public int? SlotMinutes { get; set; }
    public string? Reason { get; set; }
}

// ---------- مالی ----------

public sealed class InvoiceItemDto
{
    public string Description { get; set; } = string.Empty;
    public int Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public sealed class InvoiceDto
{
    public Guid Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public Guid PatientId { get; set; }
    public Guid? AppointmentId { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Remaining { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public IReadOnlyList<InvoiceItemDto> Items { get; set; } = Array.Empty<InvoiceItemDto>();
}

public sealed class CreateInvoiceRequest
{
    public Guid? AppointmentId { get; set; }
    public Guid? ServiceId { get; set; }
    public decimal Discount { get; set; }
    public string? Note { get; set; }
}

public sealed class PaymentDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public Guid? InvoiceId { get; set; }
    public Guid? AppointmentId { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsDeposit { get; set; }
    public DateTime PaidAt { get; set; }
}

public sealed class RecordPaymentRequest
{
    public Guid? InvoiceId { get; set; }
    public Guid? AppointmentId { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "cash";
    public bool IsDeposit { get; set; }
}

public sealed class ExpenseDto
{
    public Guid Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? Description { get; set; }
    public DateTime SpentAt { get; set; }
}

public sealed class AddExpenseRequest
{
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? Description { get; set; }
    public DateTime? SpentAt { get; set; }
}

public sealed class SmsLogDto
{
    public Guid Id { get; set; }
    public string Mobile { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public sealed class AppointmentDto
{
    public Guid Id { get; set; }
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public string DoctorSpecialty { get; set; } = string.Empty;
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientMobile { get; set; } = string.Empty;
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
    public DateTime VisitDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public decimal Fee { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// ثبت نوبت. منشی می‌تواند بیمار موجود را با <see cref="PatientId"/> بدهد یا
/// بیمار حضوری تازه را با نام و موبایل بسازد (موبایل تکراری = همان بیمار).
/// </summary>
public sealed class BookAppointmentRequest
{
    public Guid DoctorId { get; set; }
    public Guid? PatientId { get; set; }
    public string? PatientFullName { get; set; }
    public string? PatientMobile { get; set; }
    public Guid? ServiceId { get; set; }
    public DateTime StartAtUtc { get; set; }
    public string? Source { get; set; }
    public string? Note { get; set; }
}

/// <summary>پاسخ رزرو: نوبت ثبت‌شده و زمان باقی‌ماندهٔ پرداخت (برای رزرو آنلاین).</summary>
public sealed class BookAppointmentResult
{
    public AppointmentDto Appointment { get; set; } = new();
    public bool RequiresPayment { get; set; }
    public decimal DepositAmount { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

/// <summary>
/// یک اسلات آزاد قابل‌رزرو. <c>StartAtUtc</c>/<c>EndAtUtc</c> رشتهٔ ISO-UTC هستند
/// (برای round-trip دقیق به درخواست رزرو، دور از سریالایزر شمسی)؛ <c>LocalStart</c>
/// برچسب ساعت محلی کلینیک برای نمایش است.
/// </summary>
public sealed class AvailableSlotDto
{
    public string StartAtUtc { get; set; } = string.Empty;
    public string EndAtUtc { get; set; } = string.Empty;
    public string LocalStart { get; set; } = string.Empty;
}

/// <summary>دسترس‌پذیری یک پزشک در یک تاریخ محلی.</summary>
public sealed class DoctorAvailabilityDto
{
    public Guid DoctorId { get; set; }
    public string Date { get; set; } = string.Empty;
    public bool IsPublished { get; set; }
    public IReadOnlyList<AvailableSlotDto> Slots { get; set; } = Array.Empty<AvailableSlotDto>();
}

/// <summary>
/// درخواست رزرو آنلاین بیمار (عمومی): پزشک + خدمت + یک اسلات آزاد + مشخصات بیمار.
/// موبایل کلید بیمار است؛ اگر سابقه دارد همان پرونده، وگرنه پروندهٔ تازه ساخته
/// می‌شود. قیمت/بیعانه همیشه از سرور محاسبه می‌شود.
/// </summary>
public sealed class OnlineBookingRequest
{
    public Guid DoctorId { get; set; }
    public Guid? ServiceId { get; set; }
    public string StartAtUtc { get; set; } = string.Empty;
    public string PatientFullName { get; set; } = string.Empty;
    public string PatientMobile { get; set; } = string.Empty;
    public string? Note { get; set; }
}

// ---------- ویزیت (Encounter) ----------

public sealed class EncounterDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public Guid? AppointmentId { get; set; }
    public string ChiefComplaint { get; set; } = string.Empty;
    public decimal? HeightCm { get; set; }
    public decimal? WeightKg { get; set; }
    public string? BloodPressure { get; set; }
    public decimal? TemperatureC { get; set; }
    public int? Pulse { get; set; }
    public string? Examination { get; set; }
    public string? Diagnosis { get; set; }
    public string? IcdCode { get; set; }
    public string? Plan { get; set; }
    public DateTime? FollowUpDate { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class EncounterRequest
{
    public Guid DoctorId { get; set; }
    public Guid? AppointmentId { get; set; }
    public string ChiefComplaint { get; set; } = string.Empty;
    public decimal? HeightCm { get; set; }
    public decimal? WeightKg { get; set; }
    public string? BloodPressure { get; set; }
    public decimal? TemperatureC { get; set; }
    public int? Pulse { get; set; }
    public string? Examination { get; set; }
    public string? Diagnosis { get; set; }
    public string? IcdCode { get; set; }
    public string? Plan { get; set; }
    public DateTime? FollowUpDate { get; set; }
}

// ---------- نسخه (Prescription) ----------

public sealed class PrescriptionItemDto
{
    public Guid Id { get; set; }
    public string DrugName { get; set; } = string.Empty;
    public string? Dose { get; set; }
    public string? Frequency { get; set; }
    public int? DurationDays { get; set; }
    public string? Instructions { get; set; }
    public int RefillsAllowed { get; set; }
    public int RefillsUsed { get; set; }
    public bool CanRefill { get; set; }
}

public sealed class PrescriptionDto
{
    public Guid Id { get; set; }
    public Guid EncounterId { get; set; }
    public Guid DoctorId { get; set; }
    public string? Notes { get; set; }
    public DateTime IssuedAt { get; set; }
    public IReadOnlyList<PrescriptionItemDto> Items { get; set; } = Array.Empty<PrescriptionItemDto>();
    public IReadOnlyList<DrugInteractionDto> Interactions { get; set; } = Array.Empty<DrugInteractionDto>();
}

public sealed class PrescriptionItemRequest
{
    public string DrugName { get; set; } = string.Empty;
    public string? Dose { get; set; }
    public string? Frequency { get; set; }
    public int? DurationDays { get; set; }
    public string? Instructions { get; set; }
    public int RefillsAllowed { get; set; }
}

public sealed class DrugInteractionDto
{
    public string DrugA { get; set; } = string.Empty;
    public string DrugB { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public sealed class MedicationRecordDto
{
    public Guid EncounterId { get; set; }
    public string DrugName { get; set; } = string.Empty;
    public string? Dose { get; set; }
    public string? Frequency { get; set; }
    public int? DurationDays { get; set; }
    public DateTime IssuedAt { get; set; }
}

public sealed class SetEmergencyContactRequest
{
    public string? EmergencyContact { get; set; }
}

public sealed class RescheduleRequest
{
    public DateTime StartAtUtc { get; set; }
}

public sealed class InteractionRuleRequest
{
    public string DrugA { get; set; } = string.Empty;
    public string DrugB { get; set; } = string.Empty;
    public string Severity { get; set; } = "moderate";
    public string? Description { get; set; }
}

public sealed class PrescriptionRequest
{
    public string? Notes { get; set; }
    public List<PrescriptionItemRequest> Items { get; set; } = new();
}

// ---------- صف پذیرش ----------

public sealed class QueueTicketDto
{
    public Guid Id { get; set; }
    public Guid DoctorId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid? AppointmentId { get; set; }
    public int QueueNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public bool IsArrived { get; set; }
    public int DeferCount { get; set; }
    public int? PredictedMinutes { get; set; }
    public int? ActualMinutes { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public int? EstimatedWaitMinutes { get; set; }
    public DateTime ServiceDate { get; set; }
}

public sealed class EnqueueRequest
{
    public Guid? PatientId { get; set; }
    public string? PatientFullName { get; set; }
    public string? PatientMobile { get; set; }
    public Guid? AppointmentId { get; set; }
    public string? Source { get; set; }
    public int? PredictedMinutes { get; set; }
    public string? Complaint { get; set; }
    public string? AgeGroup { get; set; }
    public bool IsFollowUp { get; set; }
}

public sealed class QueueStateDto
{
    public Guid DoctorId { get; set; }
    public DateTime ServiceDate { get; set; }
    public QueueTicketDto? Current { get; set; }
    public IReadOnlyList<QueueTicketDto> Waiting { get; set; } = Array.Empty<QueueTicketDto>();
    public IReadOnlyList<QueueTicketDto> All { get; set; } = Array.Empty<QueueTicketDto>();
}

/// <summary>نمای امن نمایشگر سالن: فقط شماره‌ها و وضعیت، بدون نام/موبایل بیمار.</summary>
public sealed class QueueBoardDto
{
    public Guid DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
    public int? CurrentNumber { get; set; }
    public IReadOnlyList<int> WaitingNumbers { get; set; } = Array.Empty<int>();
}

