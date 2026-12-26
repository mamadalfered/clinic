namespace Clinic.Core.Common.Security;

/// <summary>
/// کلیدهای مجوز — منبع یکتای سطوح دسترسی.
///
/// <para>
/// الگوی نام‌گذاری: <c>دامنه.عمل</c>. این کلیدها در Claim توکن و در Policyها و در
/// <c>docs/SECURITY.md</c> مستند می‌شوند.
/// </para>
/// </summary>
public static class PermissionKeys
{
    /* ---------- هسته (بیمار/پزشک/خدمات/نوبت/ویزیت) ---------- */
    public const string CareRead = "care.read";
    public const string CareWrite = "care.write";
    /// <summary>دسترسی به اطلاعات هویتی بیمار (شماره تماس) در پاسخ API.</summary>
    public const string CarePii = "care.pii";

    /* ---------- گزارش و داشبورد ---------- */
    public const string ReportsRead = "reports.read";

    /* ---------- مالی/صندوق ---------- */
    public const string BillingRead = "billing.read";
    public const string BillingWrite = "billing.write";

    /* ---------- موجودی انبار ---------- */
    public const string InventoryRead = "inventory.read";
    public const string InventoryWrite = "inventory.write";

    /* ---------- مدیریت کاتالوگ تخصص ---------- */
    public const string SpecialtiesManage = "specialties.manage";

    /* ---------- بارگذاری و مدیریت فایل ---------- */
    public const string FilesUpload = "files.upload";
    public const string FilesManage = "files.manage";

    public static readonly IReadOnlyCollection<string> All = new[]
    {
        CareRead, CareWrite, CarePii,
        ReportsRead, BillingRead, BillingWrite,
        InventoryRead, InventoryWrite, SpecialtiesManage,
        FilesUpload, FilesManage,
    };

    /// <summary>پیش‌وند Policy — هر کلید مجوز با این پیشوند به Policy تبدیل می‌شود.</summary>
    public const string PolicyPrefix = "Perm:";
}

/// <summary>
/// بستهٔ نقش → مجوزها.
///
/// <para>
/// نقش = «مجموعهٔ مجوز» است. هر Endpoint باید صریحاً مجوز لازم را بخواهد؛
/// افزودن مجوز تازه به نقش نباید ناخواسته دسترسی باز کند.
/// </para>
/// </summary>
public static class RolePermissions
{
    /* کاربر عمومی (بیمار): فقط بارگذاری فایل. */
    private static readonly string[] UserBase =
    {
        PermissionKeys.FilesUpload,
    };

    /* دسترسی بالینی/عملیاتی هسته (پزشک). */
    private static readonly string[] Care =
    {
        PermissionKeys.CareRead, PermissionKeys.CareWrite,
        PermissionKeys.FilesUpload, PermissionKeys.FilesManage,
    };

    /* پرستار: هسته + موجودی (مواد مصرفی). */
    private static readonly string[] Nurse =
    {
        PermissionKeys.CareRead, PermissionKeys.CareWrite,
        PermissionKeys.FilesUpload, PermissionKeys.FilesManage,
        PermissionKeys.InventoryRead, PermissionKeys.InventoryWrite,
    };

    /* منشی/پذیرش: هسته + دید PII + مالی (خواندنی/نوشتنی) + صندوق + گزارش. */
    private static readonly string[] Receptionist =
    {
        PermissionKeys.CareRead, PermissionKeys.CareWrite, PermissionKeys.CarePii,
        PermissionKeys.FilesUpload, PermissionKeys.FilesManage,
        PermissionKeys.BillingRead, PermissionKeys.BillingWrite,
        PermissionKeys.InventoryRead, PermissionKeys.ReportsRead,
    };

    /* صندوق‌دار: خوانش بیمار + مالی/صندوق + گزارش (بدون ویرایش بالینی). */
    private static readonly string[] Cashier =
    {
        PermissionKeys.CareRead, PermissionKeys.CarePii, PermissionKeys.FilesUpload,
        PermissionKeys.BillingRead, PermissionKeys.BillingWrite, PermissionKeys.ReportsRead,
    };

    /* حسابدار: مالی/صندوق + گزارش (بدون ویرایش بالینی و بدون PII). */
    private static readonly string[] Accountant =
    {
        PermissionKeys.CareRead, PermissionKeys.FilesUpload,
        PermissionKeys.BillingRead, PermissionKeys.BillingWrite, PermissionKeys.ReportsRead,
    };

    private static readonly IReadOnlyDictionary<string, string[]> Map =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [Core.Common.Constants.Roles.Admin] = PermissionKeys.All.ToArray(),
            [Core.Common.Constants.Roles.Manager] = PermissionKeys.All.ToArray(),
            [Core.Common.Constants.Roles.Doctor] = Care,
            [Core.Common.Constants.Roles.Nurse] = Nurse,
            [Core.Common.Constants.Roles.Receptionist] = Receptionist,
            [Core.Common.Constants.Roles.Cashier] = Cashier,
            [Core.Common.Constants.Roles.Accountant] = Accountant,
            [Core.Common.Constants.Roles.User] = UserBase,
        };

    /// <summary>مجوزهای یک نقش؛ نقش ناشناخته = بدون مجوز.</summary>
    public static IReadOnlyCollection<string> ForRole(string? role) =>
        role is not null && Map.TryGetValue(role, out var permissions)
            ? permissions
            : Array.Empty<string>();

    /// <summary>اجتماع مجوزهای چند نقش (اتحاد، بدون تکرار).</summary>
    public static IReadOnlyCollection<string> ForRoles(IEnumerable<string>? roles) =>
        (roles ?? Array.Empty<string>())
            .SelectMany(ForRole)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
