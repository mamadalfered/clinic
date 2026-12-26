using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>وضعیت ارسال پیامک.</summary>
public static class SmsLogStatuses
{
    public const string Sent = "sent";
    public const string Failed = "failed";
    public const string Logged = "logged"; // فقط لاگ (توسعه/بدون درگاه)

    public static bool IsValid(string? status) => status is Sent or Failed or Logged;
}

/// <summary>نوع پیامک.</summary>
public static class SmsKinds
{
    public const string Otp = "otp";
    public const string Confirmation = "confirmation";
    public const string Reminder24 = "reminder24";
    public const string Reminder2 = "reminder2";
}

/// <summary>لاگ ارسال پیامک (برای ردیابی و جلوگیری از یادآوری تکراری).</summary>
public sealed class SmsLog : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Mobile { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public string Kind { get; private set; } = SmsKinds.Confirmation;
    public string Status { get; private set; } = SmsLogStatuses.Logged;
    public string? ProviderMessageId { get; private set; }
    public Guid? AppointmentId { get; private set; }

    private SmsLog() { } // EF

    public static SmsLog Create(string mobile, string body, string kind, string status,
        string? providerMessageId, Guid? appointmentId, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(mobile))
            throw new AppValidationException("شمارهٔ مقصد نامعتبر است.");
        if (!SmsLogStatuses.IsValid(status))
            throw new AppValidationException("وضعیت پیامک نامعتبر است.");

        return new SmsLog
        {
            Mobile = mobile.Trim(),
            Body = (body ?? string.Empty).Trim(),
            Kind = kind,
            Status = status,
            ProviderMessageId = string.IsNullOrWhiteSpace(providerMessageId) ? null : providerMessageId.Trim(),
            AppointmentId = appointmentId,
            CreatedAt = nowUtc,
        };
    }
}
