using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>شدت تداخل دارویی.</summary>
public static class InteractionSeverities
{
    public const string Mild = "mild";
    public const string Moderate = "moderate";
    public const string Severe = "severe";

    public static bool IsValid(string? severity) => severity is Mild or Moderate or Severe;
}

/// <summary>یک جفت دارو که تداخل دارند (نام مؤثره، بدون حساسیت به بزرگی/کوچکی).</summary>
public sealed record DrugInteraction(string DrugA, string DrugB, string Severity, string? Description);

/// <summary>
/// قانون تداخل دارویی: دو مادهٔ مؤثره در کنار هم هشدار تولید می‌کنند.
/// تطبیق «بدون ترتیب» است (A,B == B,A).
/// </summary>
public sealed class DrugInteractionRule : BaseEntity
{
    public const int NameMaxLength = 120;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string DrugA { get; private set; } = string.Empty;
    public string DrugB { get; private set; } = string.Empty;
    public string Severity { get; private set; } = InteractionSeverities.Moderate;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    private DrugInteractionRule() { } // EF

    public static DrugInteractionRule Create(string drugA, string drugB, string severity, string? description,
        DateTime nowUtc)
    {
        var a = (drugA ?? string.Empty).Trim();
        var b = (drugB ?? string.Empty).Trim();
        if (a.Length is < 1 or > NameMaxLength || b.Length is < 1 or > NameMaxLength)
            throw new AppValidationException("نام داروهای تداخل نامعتبر است.");
        if (string.Equals(Normalize(a), Normalize(b), StringComparison.Ordinal))
            throw new AppValidationException("دو داروی یکسان تداخل محسوب نمی‌شود.");
        if (!InteractionSeverities.IsValid(severity))
            throw new AppValidationException("شدت تداخل نامعتبر است.");

        // ذخیره به‌صورت مرتب‌شده تا تطبیق بدون‌ترتیب ساده شود.
        string first = a, second = b;
        if (string.CompareOrdinal(Normalize(a), Normalize(b)) > 0)
            (first, second) = (b, a);
        return new DrugInteractionRule
        {
            DrugA = first,
            DrugB = second,
            Severity = severity,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            IsActive = true,
            CreatedAt = nowUtc,
        };
    }

    public static string Normalize(string name) => name.Trim().ToLowerInvariant();

    /// <summary>
    /// یافتن تداخل‌ها بین مجموعه‌ای از نام داروها. هر قانون فعال که هر دو طرفش
    /// (تطبیق جزئی، بی‌حساس به بزرگی) در نسخه باشد، یک هشدار تولید می‌کند.
    /// </summary>
    public static IReadOnlyList<DrugInteraction> Detect(IReadOnlyCollection<string> drugNames,
        IReadOnlyCollection<DrugInteractionRule> rules)
    {
        var normalized = drugNames
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(Normalize)
            .Distinct()
            .ToArray();

        var results = new List<DrugInteraction>();
        foreach (var rule in rules.Where(r => r.IsActive))
        {
            var a = Normalize(rule.DrugA);
            var b = Normalize(rule.DrugB);
            // تطبیق جزئی: نام دارو می‌تواند شامل اسام تجاری باشد (مثل «وارفارین ۵mg»).
            var hasA = normalized.Any(n => n.Contains(a, StringComparison.Ordinal));
            var hasB = normalized.Any(n => n.Contains(b, StringComparison.Ordinal));
            if (hasA && hasB)
                results.Add(new DrugInteraction(rule.DrugA, rule.DrugB, rule.Severity, rule.Description));
        }

        return results;
    }
}
