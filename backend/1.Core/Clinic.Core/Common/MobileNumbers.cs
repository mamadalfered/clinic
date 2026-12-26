namespace Clinic.Core.Common;

/// <summary>
/// نرمال‌سازی و اعتبارسنجی شمارهٔ موبایل (ایرانی + بین‌المللی).
///
/// <para>
/// ⚠️ چرا نرمال‌سازی اجباری است: اگر <c>+98912…</c> و <c>0912…</c> و
/// <c>۰۹۱۲…</c> (ارقام فارسی) هر سه ذخیره شوند، یک کاربر سه حساب می‌گیرد و
/// یکتایی موبایل بی‌معنا می‌شود.
/// </para>
///
/// <para>
/// شکل ذخیره‌شدهٔ ایران همیشه <c>09xxxxxxxxx</c> (۱۱ رقم) است؛ همین شکل در
/// Claim و پاسخ API می‌آید (سازگاری کامل با کلاینت‌های قدیمی). شمارهٔ
/// بین‌المللی به شکل E.164 یعنی <c>+&lt;کدکشور&gt;&lt;شماره&gt;</c> ذخیره می‌شود
/// (مثلاً <c>+12025551234</c>).
/// </para>
///
/// <para>
/// ⚠️ شمارهٔ بین‌المللی فقط با پیش‌وند «+» یا «00» پذیرفته می‌شود؛ رقمِ بدون
/// پیش‌وند، ایرانی تفسیر می‌شود. اعتبارسنجی بین‌المللی شکل عمومی E.164 است
/// (۸ تا ۱۵ رقم، بدون صفر ابتدایی)؛ فهرست کشورهای واقعی در فرانت است و کاربر
/// فقط از آن انتخاب می‌کند، پس این‌جا نیازی به بانک کد کشورها نیست.
/// </para>
/// </summary>
public static class MobileNumbers
{
    public const int Length = 11;
    public const string Prefix = "09";

    /// <summary>
    /// طول ستون دیتابیس برای موبایل: E.164 تا ۱۶ کاراکتر («+» + ۱۵ رقم) است؛
    /// ۲۰ انتخاب شده تا هم ایران (۱۱) و هم بین‌المللی جا شوند و حاشیهٔ امن بماند.
    /// پیکربندی‌های EF باید از همین ثابت استفاده کنند نه عدد جادویی.
    /// </summary>
    public const int StorageLength = 20;

    private const string IranCode = "98";

    /// <summary>تبدیل ارقام فارسی/عربی به لاتین، حذف جداکننده‌ها و نرمال‌سازی.</summary>
    public static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;

        var trimmed = raw.Trim();
        var hasPlus = trimmed.StartsWith('+');

        var buffer = new System.Text.StringBuilder(trimmed.Length);

        foreach (var character in trimmed)
        {
            if (character is ' ' or '-' or '(' or ')' or '\u200c' or '\u00a0' or '.') continue;
            if (character == '+') continue;

            var digit = character switch
            {
                >= '۰' and <= '۹' => (char)('0' + (character - '۰')),
                >= '٠' and <= '٩' => (char)('0' + (character - '٠')),
                >= '0' and <= '9' => character,
                _ => '\0',
            };

            if (digit == '\0') return string.Empty;

            buffer.Append(digit);
        }

        var digits = buffer.ToString();
        if (digits.Length == 0) return string.Empty;

        // پیش‌وند بین‌المللی: «+» یا «00».
        var isInternational = hasPlus || digits.StartsWith("00", StringComparison.Ordinal);
        if (isInternational)
        {
            if (digits.StartsWith("00", StringComparison.Ordinal)) digits = digits[2..];

            // ایرانِ بین‌المللی (+98/0098) → همان شکل ملی 09xxxxxxxxx.
            if (digits.StartsWith(IranCode, StringComparison.Ordinal))
                return NormalizeIranian(digits[IranCode.Length..]);

            return "+" + digits;
        }

        // رقم بدون پیش‌وند → تفسیر ایرانی (سازگاری عقب‌رو).
        if (digits.StartsWith(IranCode, StringComparison.Ordinal) && digits.Length == 12)
            digits = digits[IranCode.Length..];

        return NormalizeIranian(digits);
    }

    /// <summary>۹۱۲… (۱۰ رقم) → ۰۹۱۲…؛ ۰۹۱۲… بدون تغییر می‌ماند.</summary>
    private static string NormalizeIranian(string national) =>
        national.Length == 10 && national.StartsWith('9') ? "0" + national : national;

    public static bool IsValid(string? normalized)
    {
        if (string.IsNullOrEmpty(normalized)) return false;

        if (normalized.StartsWith('+'))
        {
            var digits = normalized[1..];
            return digits.Length is >= 8 and <= 15
                && digits[0] is >= '1' and <= '9'
                && digits.All(char.IsAsciiDigit);
        }

        return normalized.Length == Length
            && normalized.StartsWith(Prefix, StringComparison.Ordinal)
            && normalized.All(char.IsAsciiDigit);
    }

    /// <summary>نرمال‌سازی + خطای دامنه با پیام کاربری دوزبانه.</summary>
    public static string Require(string? raw)
    {
        var normalized = Normalize(raw);

        if (!IsValid(normalized))
            throw new Exceptions.AppValidationException(
                Localization.UserMessages.Get("auth.mobileInvalid"));

        return normalized;
    }

    /// <summary>پوشاندن وسط شماره برای لاگ: ایران <c>0912***6789</c>، بین‌المللی <c>+120***234</c>.</summary>
    public static string Mask(string? normalized)
    {
        var value = Normalize(normalized);

        if (value.StartsWith('+'))
        {
            var digits = value[1..];
            return digits.Length >= 7 ? $"+{digits[..3]}***{digits[^3..]}" : "***";
        }

        return value.Length == Length ? $"{value[..4]}***{value[7..]}" : "***";
    }
}