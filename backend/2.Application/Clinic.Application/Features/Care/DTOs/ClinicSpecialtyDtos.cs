namespace Clinic.Application.Features.Care.DTOs;

/// <summary>خروجی کاتالوگ تخصص.</summary>
public sealed class SpecialtyDto
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>درخواست افزودن تخصص.</summary>
public sealed class SpecialtyCreateRequest
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int SortOrder { get; set; }
}

/// <summary>ویرایش تخصص (کلید ثابت است تا ارجاعات پزشک/خدمت نشکند).</summary>
public sealed class SpecialtyUpdateRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
