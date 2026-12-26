namespace Clinic.Core.Common.Constants;

/// <summary>
/// نقش‌های سامانه. کلیدها روی «سیم» (Claim و پاسخ API) همیشه snake_case هستند.
///
/// <para>
/// این پروژه کلینیک است: مدیر سامانه، منشی/پذیرش و پزشک. مجوزها با کلید
/// (<c>care.read</c> / <c>care.write</c>) کنترل می‌شوند، نه با نام نقش.
/// </para>
/// </summary>
public static class Roles
{
    public const string Admin = "admin";
    public const string Manager = "manager";
    public const string Doctor = "doctor";
    public const string Nurse = "nurse";
    public const string Receptionist = "receptionist";
    public const string Cashier = "cashier";
    public const string Accountant = "accountant";
    public const string User = "user";

    public static readonly IReadOnlyCollection<string> All = new[]
    {
        Admin, Manager, Doctor, Nurse, Receptionist, Cashier, Accountant, User,
    };

    /// <summary>نقشی که کاربر در ثبت‌نام خودش انتخاب می‌کند (بیمار).</summary>
    public static readonly IReadOnlyCollection<string> SelfSelectable = new[] { User };

    public static bool IsValid(string? role) =>
        !string.IsNullOrWhiteSpace(role) && All.Contains(role);

    public static bool IsSelfSelectable(string? role) =>
        !string.IsNullOrWhiteSpace(role) && SelfSelectable.Contains(role);

    /// <summary>نمایش نام نقش (فقط UI؛ روی سیم همان snake_case است).</summary>
    public static string Label(string role) => role switch
    {
        Admin => "مدیر کلینیک",
        Manager => "مدیر / پشتیبان",
        Doctor => "پزشک",
        Nurse => "پرستار",
        Receptionist => "منشی / پذیرش",
        Cashier => "صندوق‌دار",
        Accountant => "حسابدار",
        User => "بیمار",
        _ => role,
    };
}
