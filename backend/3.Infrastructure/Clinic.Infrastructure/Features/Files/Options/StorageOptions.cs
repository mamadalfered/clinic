namespace Clinic.Infrastructure.Features.Files.Options;

/// <summary>
/// تنظیمات ذخیره‌سازی فایل (ADR-017).
///
/// <para>
/// ⚠️ <c>RootPath</c> نسبی نسبت به <c>ContentRoot</c> برنامه تفسیر می‌شود؛
/// مسیر مطلق هم پذیرفته است. در تولید این مسیر باید روی volume پایدار باشد،
/// نه داخل پوشهٔ بیلد.
/// </para>
/// </summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>ریشهٔ ذخیره‌سازی؛ پیش‌فرض <c>uploads</c>.</summary>
    public string RootPath { get; set; } = "uploads";

    /// <summary>
    /// سقف کل بدنهٔ درخواست آپلود (بایت). بزرگ‌تر از سقف ویدئو است تا
    /// سربار multipart هم جا شود.
    /// </summary>
    public long MaxRequestBytes { get; set; } = 130L * 1024 * 1024;
}
