namespace Clinic.Application.Common.Pagination;

/// <summary>نتیجهٔ صفحه‌بندی‌شده — فرانت با همین ساختار صفحه‌بندی می‌سازد.</summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    /// <summary>
    /// شمارنده‌های فیلتر همان کوئری (اختیاری). فقط برای فهرست‌هایی پر می‌شود
    /// که UI شمارنده دارد؛ مقدار <c>null</c> در JSON نوشته نمی‌شود تا پاسخ
    /// فهرست‌های ساده بزرگ‌تر از لازم نشود.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<FacetDto>? Facets { get; set; }

    public static PagedResult<T> Create(List<T> items, int totalCount, int page, int pageSize)
        => new()
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
        };

    public static PagedResult<T> Create(List<T> items, int totalCount, int page, int pageSize,
        List<FacetDto>? facets)
        => new()
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            Facets = facets is { Count: > 0 } ? facets : null,
        };

    public static PagedResult<T> Empty(int page, int pageSize)
        => new() { Items = new List<T>(), TotalCount = 0, Page = page, PageSize = pageSize };
}
