using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>روش و وضعیت پرداخت.</summary>
public static class PaymentMethods
{
    public const string Cash = "cash";
    public const string Card = "card";
    public const string Online = "online";
    public const string Credit = "credit"; // از کیف پول بیمار

    public static bool IsValid(string? method) => method is Cash or Card or Online or Credit;
}

public static class PaymentStatuses
{
    public const string Pending = "pending";
    public const string Paid = "paid";
    public const string Failed = "failed";
    public const string Refunded = "refunded";

    public static bool IsValid(string? status) => status is Pending or Paid or Failed or Refunded;
}

/// <summary>
/// یک پرداخت. برای رزرو آنلاین با بیعانه، `IsDeposit=true` و در ابتدا `pending`
/// است؛ پس از تأیید درگاه → `paid` و نوبت تأیید می‌شود.
/// </summary>
public sealed class Payment : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PatientId { get; private set; }
    public Guid? InvoiceId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public decimal Amount { get; private set; }
    public string Method { get; private set; } = PaymentMethods.Cash;
    public string Status { get; private set; } = PaymentStatuses.Paid;
    public bool IsDeposit { get; private set; }
    public string? GatewayAuthority { get; private set; }
    public string? GatewayRefId { get; private set; }
    public decimal RefundedAmount { get; private set; }
    public Guid? PaidByUserId { get; private set; }
    public DateTime PaidAt { get; private set; }

    private Payment() { } // EF

    public static Payment Create(Guid patientId, Guid? invoiceId, Guid? appointmentId, decimal amount,
        string? method, bool isDeposit, Guid? paidByUserId, DateTime nowUtc, string? gatewayAuthority = null,
        string? status = null)
    {
        if (patientId == Guid.Empty)
            throw new AppValidationException("بیمار پرداخت نامعتبر است.");
        if (amount <= 0)
            throw new AppValidationException("مبلغ پرداخت باید مثبت باشد.");

        var normalizedMethod = method ?? PaymentMethods.Cash;
        if (!PaymentMethods.IsValid(normalizedMethod))
            throw new AppValidationException("روش پرداخت نامعتبر است.");

        var normalizedStatus = status ?? (normalizedMethod == PaymentMethods.Online
            ? PaymentStatuses.Pending
            : PaymentStatuses.Paid);

        return new Payment
        {
            PatientId = patientId,
            InvoiceId = invoiceId,
            AppointmentId = appointmentId,
            Amount = amount,
            Method = normalizedMethod,
            IsDeposit = isDeposit,
            Status = normalizedStatus,
            GatewayAuthority = string.IsNullOrWhiteSpace(gatewayAuthority) ? null : gatewayAuthority.Trim(),
            PaidByUserId = paidByUserId,
            PaidAt = nowUtc,
            CreatedAt = nowUtc,
        };
    }

    /// <summary>تأیید پرداخت آنلاین (verify) — idempotent: اگر قبلاً paid بود، دوباره اعمال نمی‌کند.</summary>
    public void Confirm(string? refId, DateTime nowUtc)
    {
        if (Status == PaymentStatuses.Paid)
            return;
        Status = PaymentStatuses.Paid;
        GatewayRefId = string.IsNullOrWhiteSpace(refId) ? GatewayRefId : refId.Trim();
        PaidAt = nowUtc;
        UpdatedAt = nowUtc;
    }

    public void MarkFailed(DateTime nowUtc)
    {
        Status = PaymentStatuses.Failed;
        UpdatedAt = nowUtc;
    }

    public void Refund(decimal amount, DateTime nowUtc)
    {
        if (amount <= 0 || amount > Amount - RefundedAmount)
            throw new AppValidationException("مبلغ استرداد نامعتبر است.");
        RefundedAmount += amount;
        if (RefundedAmount >= Amount)
            Status = PaymentStatuses.Refunded;
        UpdatedAt = nowUtc;
    }
}

/// <summary>هزینهٔ کلینیک (اجاره، حقوق، مواد مصرفی، …).</summary>
public sealed class Expense : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Category { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public string? Description { get; private set; }
    public DateTime SpentAt { get; private set; }
    public Guid? ByUserId { get; private set; }

    private Expense() { } // EF

    public static Expense Create(string? category, decimal amount, string? description,
        DateTime spentAt, Guid? byUserId, DateTime nowUtc)
    {
        var cat = (category ?? string.Empty).Trim();
        if (cat.Length is < 1 or > 60)
            throw new AppValidationException("دستهٔ هزینه نامعتبر است.");
        if (amount <= 0)
            throw new AppValidationException("مبلغ هزینه باید مثبت باشد.");

        return new Expense
        {
            Category = cat,
            Amount = amount,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            SpentAt = spentAt,
            ByUserId = byUserId,
            CreatedAt = nowUtc,
        };
    }
}
