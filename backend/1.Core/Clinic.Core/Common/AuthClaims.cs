namespace Clinic.Core.Common;

/// <summary>
/// نام Claimهای سفارشی برنامه.
///
/// <para>
/// ⚠️ چرا ثابت و نه رشتهٔ خام: یک تایپوی ساده در نام Claim باعث می‌شود
/// مجوزها بی‌صدا از کار بیفتند (کاربر ۴۰۳ می‌گیرد و هیچ خطای کامپایلی هم
/// نیست). همهٔ تولید و مصرف‌کننده‌ها باید از همین ثابت‌ها استفاده کنند.
/// </para>
/// </summary>
public static class AuthClaims
{
    /// <summary>شناسهٔ کاربر (Guid).</summary>
    public const string UserId = "sub";

    /// <summary>نام نمایشی کاربر.</summary>
    public const string FullName = "name";

    /// <summary>ایمیل کاربر.</summary>
    public const string Email = "email";
    public const string Mobile = "mobile";

    /// <summary>کلید مجوز (مثلاً <c>items.create</c>) — ممکن است چندتا باشد.</summary>
    public const string Permission = "perm";

    /// <summary>کلید نقش (مثلاً <c>admin</c>) — ممکن است چندتا باشد.</summary>
    public const string Role = "role";

    /// <summary>نسخهٔ امنیتی توکن — با تغییر رمز/خروج همه‌جا باطل می‌شود.</summary>
    public const string SecurityStamp = "sst";
}
