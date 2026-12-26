namespace Clinic.Application.Common.Helpers;

/// <summary>پوشاندن دادهٔ حساس (PII) وقتی کاربر مجوز <c>care.pii</c> ندارد.</summary>
public static class Pii
{
    /// <summary>اگر مجاز نیستی، مقدار را به یک placeholder قابل‌تشخیص تبدیل می‌کند.</summary>
    public static string Mask(string? value, bool allowed) =>
        allowed ? (value ?? string.Empty) : (string.IsNullOrEmpty(value) ? string.Empty : "•••");
}
