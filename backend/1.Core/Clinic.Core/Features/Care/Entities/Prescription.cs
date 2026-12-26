using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// نسخهٔ صادرشده برای یک ویزیت. حداقل یک قلم دارو لازم است تا نسخهٔ خالی ثبت
/// نشود. چاپ در فاز بعد (قالب A5/A4).
/// </summary>
public sealed class Prescription : BaseEntity
{
    public const int ItemLimit = 20;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EncounterId { get; private set; }
    public Guid DoctorId { get; private set; }
    public string? Notes { get; private set; }
    public DateTime IssuedAt { get; private set; }
    public IReadOnlyList<PrescriptionItem> Items => _items;
    private readonly List<PrescriptionItem> _items = new();

    private Prescription() { } // EF

    public static Prescription Create(Guid encounterId, Guid doctorId, string? notes,
        IEnumerable<PrescriptionItemInput> items, DateTime nowUtc)
    {
        if (encounterId == Guid.Empty || doctorId == Guid.Empty)
            throw new AppValidationException("ویزیت یا پزشک نسخه نامعتبر است.");

        var list = (items ?? Enumerable.Empty<PrescriptionItemInput>()).ToList();
        if (list.Count == 0)
            throw new AppValidationException("نسخه باید حداقل یک قلم دارو داشته باشد.");
        if (list.Count > ItemLimit)
            throw new AppValidationException($"حداکثر {ItemLimit} قلم دارو مجاز است.");

        var trimmedNotes = (notes ?? string.Empty).Trim();
        var prescription = new Prescription
        {
            EncounterId = encounterId,
            DoctorId = doctorId,
            Notes = trimmedNotes.Length == 0 ? null : (trimmedNotes.Length > 1000 ? trimmedNotes[..1000] : trimmedNotes),
            IssuedAt = nowUtc,
            CreatedAt = nowUtc,
        };

        foreach (var input in list)
            prescription._items.Add(PrescriptionItem.Create(input, nowUtc));

        return prescription;
    }

    /// <summary>صدور یک بار تکرار برای یک قلم مشخص.</summary>
    public void IssueRefill(Guid itemId, DateTime nowUtc)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException("قلم دارو در نسخه پیدا نشد.");
        item.IssueRefill(nowUtc);
        UpdatedAt = nowUtc;
    }
}

/// <summary>یک قلم دارو روی نسخه.</summary>
public sealed class PrescriptionItem : BaseEntity
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PrescriptionId { get; private set; }
    public string DrugName { get; private set; } = string.Empty;
    public string? Dose { get; private set; }
    public string? Frequency { get; private set; }
    public int? DurationDays { get; private set; }
    public string? Instructions { get; private set; }
    public int RefillsAllowed { get; private set; }
    public int RefillsUsed { get; private set; }

    public bool CanRefill => RefillsAllowed > RefillsUsed;

    private PrescriptionItem() { } // EF

    public static PrescriptionItem Create(PrescriptionItemInput input, DateTime nowUtc)
    {
        var name = (input.DrugName ?? string.Empty).Trim();
        if (name.Length is < 1 or > 120)
            throw new AppValidationException("نام دارو الزامی است (حداکثر ۱۲۰ کاراکتر).");

        if (input.DurationDays is { } days && (days <= 0 || days > 365))
            throw new AppValidationException("تعداد روز مصرف باید بین ۱ تا ۳۶۵ باشد.");
        if (input.RefillsAllowed < 0 || input.RefillsAllowed > 12)
            throw new AppValidationException("تعداد مجاز تکرار نسخه باید بین ۰ تا ۱۲ باشد.");

        return new PrescriptionItem
        {
            DrugName = name,
            Dose = Trim(input.Dose, 60),
            Frequency = Trim(input.Frequency, 60),
            DurationDays = input.DurationDays,
            Instructions = Trim(input.Instructions, 300),
            RefillsAllowed = input.RefillsAllowed,
            RefillsUsed = 0,
            CreatedAt = nowUtc,
        };
    }

    /// <summary>صدور یک بار تکرار (refill). اگر ظرفیت تمام شده خطا می‌دهد.</summary>
    public void IssueRefill(DateTime nowUtc)
    {
        if (!CanRefill)
            throw new DomainException("تعداد مجاز تکرار این دارو به پایان رسیده است.");
        RefillsUsed += 1;
        UpdatedAt = nowUtc;
    }

    private static string? Trim(string? value, int max)
    {
        var trimmed = (value ?? string.Empty).Trim();
        if (trimmed.Length == 0) return null;
        return trimmed.Length > max ? trimmed[..max] : trimmed;
    }
}

/// <summary>ورودی خام یک قلم دارو (از DTO).</summary>
public readonly record struct PrescriptionItemInput(string DrugName, string? Dose, string? Frequency,
    int? DurationDays, string? Instructions, int RefillsAllowed);

/// <summary>یک سابقهٔ دارویی (cross-encounter) برای تاریخچهٔ بیمار.</summary>
public sealed record MedicationRecord(Guid EncounterId, string DrugName, string? Dose, string? Frequency,
    int? DurationDays, DateTime IssuedAt);
