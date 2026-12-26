using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>وضعیت فاکتور.</summary>
public static class InvoiceStatuses
{
    public const string Draft = "draft";
    public const string Issued = "issued";
    public const string PartiallyPaid = "partiallyPaid";
    public const string Paid = "paid";
    public const string Refunded = "refunded";

    public static bool IsValid(string? status) =>
        status is Draft or Issued or PartiallyPaid or Paid or Refunded;
}

/// <summary>
/// فاکتور بیمار. مبلغ‌ها همیشه سمت سرور محاسبه می‌شوند (قیمت سرویس از دیتابیس).
/// پرداخت‌ها وضعیت را به partial/paid می‌برند.
/// </summary>
public sealed class Invoice : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Number { get; private set; } = string.Empty;
    public Guid PatientId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Discount { get; private set; }
    public decimal Total { get; private set; }
    public decimal PaidAmount { get; private set; }
    public string Status { get; private set; } = InvoiceStatuses.Issued;
    public string? Note { get; private set; }
    public DateTime IssuedAt { get; private set; }

    public IReadOnlyList<InvoiceItem> Items => _items;
    private readonly List<InvoiceItem> _items = new();

    private Invoice() { } // EF

    public static Invoice Create(Guid patientId, Guid? appointmentId, string number,
        IEnumerable<InvoiceItemInput> items, decimal discount, string? note, DateTime nowUtc)
    {
        if (patientId == Guid.Empty)
            throw new AppValidationException("بیمار فاکتور نامعتبر است.");
        if (string.IsNullOrWhiteSpace(number))
            throw new AppValidationException("شمارهٔ فاکتور الزامی است.");

        var list = (items ?? Enumerable.Empty<InvoiceItemInput>()).ToList();
        if (list.Count == 0)
            throw new AppValidationException("فاکتور باید حداقل یک ردیف داشته باشد.");
        if (discount < 0)
            throw new AppValidationException("تخفیف نمی‌تواند منفی باشد.");

        var invoice = new Invoice
        {
            PatientId = patientId,
            AppointmentId = appointmentId,
            Number = number.Trim(),
            Discount = discount,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            IssuedAt = nowUtc,
            CreatedAt = nowUtc,
        };

        foreach (var input in list)
            invoice._items.Add(InvoiceItem.Create(input, nowUtc));

        invoice.Recompute();
        if (invoice.Discount > invoice.Subtotal)
            throw new AppValidationException("تخفیف نمی‌تواند بیشتر از جمع فاکتور باشد.");

        invoice.Status = InvoiceStatuses.Issued;
        return invoice;
    }

    private void Recompute()
    {
        Subtotal = _items.Sum(item => item.LineTotal);
        Total = Subtotal - Discount;
    }

    public void ApplyPayment(decimal amount, DateTime nowUtc)
    {
        if (amount <= 0)
            throw new AppValidationException("مبلغ پرداخت نامعتبر است.");
        if (Status is InvoiceStatuses.Refunded)
            throw new DomainException("فاکتور مرجوع‌شده قابل پرداخت نیست.");

        PaidAmount += amount;
        Status = PaidAmount >= Total ? InvoiceStatuses.Paid : InvoiceStatuses.PartiallyPaid;
        UpdatedAt = nowUtc;
    }

    public void Refund(DateTime nowUtc)
    {
        Status = InvoiceStatuses.Refunded;
        UpdatedAt = nowUtc;
    }

    public decimal Remaining => Math.Max(0, Total - PaidAmount);
}

/// <summary>یک ردیف فاکتور.</summary>
public sealed class InvoiceItem : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid InvoiceId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Guid? ServiceId { get; private set; }
    public int Qty { get; private set; } = 1;
    public decimal UnitPrice { get; private set; }
    public decimal LineTotal { get; private set; }

    private InvoiceItem() { } // EF

    public static InvoiceItem Create(InvoiceItemInput input, DateTime nowUtc)
    {
        var description = (input.Description ?? string.Empty).Trim();
        if (description.Length is < 1 or > 200)
            throw new AppValidationException("شرح ردیف فاکتور نامعتبر است.");
        if (input.Qty < 1)
            throw new AppValidationException("تعداد باید حداقل ۱ باشد.");
        if (input.UnitPrice < 0)
            throw new AppValidationException("مبلغ واحد نمی‌تواند منفی باشد.");

        var qty = input.Qty;
        return new InvoiceItem
        {
            Description = description,
            ServiceId = input.ServiceId,
            Qty = qty,
            UnitPrice = input.UnitPrice,
            LineTotal = qty * input.UnitPrice,
            CreatedAt = nowUtc,
        };
    }
}

/// <summary>ورودی خام یک ردیف فاکتور.</summary>
public readonly record struct InvoiceItemInput(string Description, Guid? ServiceId, int Qty, decimal UnitPrice);
