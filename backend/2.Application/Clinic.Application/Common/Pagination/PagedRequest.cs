using System.ComponentModel.DataAnnotations;

namespace Clinic.Application.Common.Pagination;

/// <summary>
/// پارامترهای صفحه‌بندی — همهٔ فهرست‌ها از این کلاس ارث می‌برند تا قرارداد
/// یکسان بماند. مقادیر خارج از بازه به‌جای خطا، «اصلاح» می‌شوند تا یک
/// <c>?page=0</c> ساده کل فهرست را به ۴۰۰ تبدیل نکند.
/// </summary>
public class PagedRequest
{
    public const int MaxPageSize = 100;
    public const int DefaultPageSize = 20;

    private int _page = 1;
    private int _pageSize = DefaultPageSize;

    [Range(1, int.MaxValue, ErrorMessage = "شمارهٔ صفحه باید بزرگ‌تر از صفر باشد.")]
    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    [Range(1, MaxPageSize, ErrorMessage = "تعداد آیتم در صفحه باید بین ۱ تا ۱۰۰ باشد.")]
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value switch
        {
            < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => value,
        };
    }

    /// <summary>ستون مرتب‌سازی — فقط ستون‌های مجاز در Repository نگاشت می‌شوند.</summary>
    public string? SortBy { get; set; }

    public bool Descending { get; set; } = true;

    public int Skip => (Page - 1) * PageSize;
}
