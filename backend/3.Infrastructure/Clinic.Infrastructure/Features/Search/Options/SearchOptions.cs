namespace Clinic.Infrastructure.Features.Search.Options;

/// <summary>
/// تنظیمات جست‌وجوی متنی — بخش <c>Search</c> در appsettings.
///
/// <para>
/// ⚠️ <c>Enabled</c> پیش‌فرض <c>false</c> است: جست‌وجوی Full-Text فقط وقتی کار
/// می‌کند که مهاجرت <c>A21_ArticleFullText</c> روی دیتابیس اعمال شده و سرویس
/// Full-Text روی SQL Server نصب باشد. روشن‌کردن آن پیش از این دو شرط، خطای
/// 7609 می‌دهد؛ پس تا تأیید اپراتور، همان <c>LIKE</c> امن اجرا می‌شود
/// (ADR-026).
/// </para>
/// </summary>
public sealed class SearchOptions
{
    public const string SectionName = "Search";

    public bool Enabled { get; set; }

    /// <summary>سقف طول عبارت — از ورودی طولانی/پرهزینه به CONTAINS جلوگیری می‌کند.</summary>
    public int MaxTermLength { get; set; } = 100;
}
