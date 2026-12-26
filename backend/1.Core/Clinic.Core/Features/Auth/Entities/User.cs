using Clinic.Core.Common;
using Clinic.Core.Common.Constants;
using Clinic.Core.Common.Localization;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Auth.Entities;

/// <summary>
/// کاربر سامانه — هویت موبایل‌محور (ADR-015).
///
/// <para>
/// ⚠️ <see cref="PasswordHash"/> هرگز در پاسخ API برنمی‌گردد؛ DTOها فقط
/// فیلدهای لازم را دارند و موجودیت هرگز مستقیم سریالایز نمی‌شود.
/// </para>
///
/// <para>
/// <see cref="SecurityStamp"/> با هر تغییر حساس (تغییر رمز، خروج از همه‌جا)
/// عوض می‌شود و توکن‌های صادرشده با نسخهٔ قدیمی باطل می‌شوند.
/// </para>
///
/// <para>
/// ⚠️ <see cref="Mobile"/> برای کاربر نهایی الزامی است ولی برای حساب‌های
/// بوت‌استرپ/پشتیبان (<c>admin@…</c>) ممکن است خالی بماند؛ به همین دلیل
/// nullable است و ایندکس یکتای آن فیلترشده است.
/// </para>
/// </summary>
public class User : BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;

    /// <summary>شمارهٔ موبایل نرمال‌شده (<c>09xxxxxxxxx</c>) — هویت ورود کاربر.</summary>
    public string? Mobile { get; set; }

    public string? FirstName { get; set; }
    public string? LastName { get; set; }

    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// هش رمز؛ برای کاربرانی که فقط با OTP وارد می‌شوند رشتهٔ خالی است.
    /// ⚠️ ورود رمزی برای این کاربران ممکن نیست، نه با رمز خالی.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    /// <summary>نسخهٔ امنیتی — با تغییر، همهٔ توکن‌های قبلی باطل می‌شوند.</summary>
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>زمان آخرین ورود موفق (برای نمایش در پنل ادمین).</summary>
    public DateTime? LastLoginAt { get; set; }

    /// <summary>زمان تکمیل پروفایل (انتخاب نقش)؛ تا آن زمان کاربر «نیمه‌ثبت‌نام» است.</summary>
    public DateTime? ProfileCompletedAt { get; set; }

    public List<UserRole> RoleAssignments { get; set; } = new();

    /* نقش pending همان «نقش موقت» پس از تکمیل پروفایل است: تا بررسی ادمین
       در توکن و مجوزها می‌آید، ولی نقش inactive هرگز. */
    public IReadOnlyCollection<string> RoleKeys =>
        RoleAssignments.Where(role => role.Status != UserRoleStatuses.Inactive)
            .Select(role => role.Role)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public IReadOnlyCollection<string> PendingRoleKeys =>
        RoleAssignments.Where(role => role.Status == UserRoleStatuses.Pending)
            .Select(role => role.Role)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public IReadOnlyCollection<string> InactiveRoleKeys =>
        RoleAssignments.Where(role => role.Status == UserRoleStatuses.Inactive)
            .Select(role => role.Role)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public bool HasRole(string role) =>
        RoleAssignments.Any(item =>
            string.Equals(item.Role, role, StringComparison.OrdinalIgnoreCase)
            && item.Status != UserRoleStatuses.Inactive);

    public bool ProfileCompleted => ProfileCompletedAt is not null;

    /// <summary>کاربری که فقط با OTP وارد می‌شود رمز ندارد.</summary>
    public bool HasPassword => !string.IsNullOrWhiteSpace(PasswordHash);

    /// <summary>فعال‌سازی حساب توسط مدیر.</summary>
    public void Activate(DateTime nowUtc)
    {
        if (IsActive) return;

        IsActive = true;
        UpdatedAt = nowUtc;
    }

    /// <summary>
    /// غیرفعال‌سازی حساب. <c>SecurityStamp</c> عوض می‌شود تا توکن‌های فعال
    /// کاربر در همان درخواست بعدی رد شوند.
    /// </summary>
    public void Deactivate(DateTime nowUtc)
    {
        if (!IsActive) return;

        IsActive = false;
        SecurityStamp = Guid.NewGuid().ToString("N");
        UpdatedAt = nowUtc;
    }

    /// <summary>
    /// فقط <c>SecurityStamp</c> را می‌چرخاند (بدون تغییر وضعیت فعال/غیرفعال) تا
    /// همهٔ Access Token‌های جاری کاربر باطل و ورود مجدد لازم شود. برای «ابطال
    /// فوری نشست‌ها» و اعمال بی‌درنگ تغییر نقش/مجوز استفاده می‌شود.
    /// </summary>
    public void TouchSecurityStamp(DateTime nowUtc)
    {
        SecurityStamp = Guid.NewGuid().ToString("N");
        UpdatedAt = nowUtc;
    }

    /// <summary>
    /// ثبت شمارهٔ موبایل تأییدشده. نرمال‌سازی اجباری است تا یک شماره با
    /// شکل‌های مختلف، چند حساب نسازد.
    /// </summary>
    public void SetVerifiedMobile(string? rawMobile, DateTime nowUtc)
    {
        Mobile = MobileNumbers.Require(rawMobile);
        UpdatedAt = nowUtc;
    }

    /// <summary>
    /// تکمیل پروفایل: انتخاب نقش + نام نمایشی.
    /// ⚠️ نقش‌های داخلی (<c>admin</c>/<c>manager</c>) از این مسیر قابل انتخاب
    /// نیستند؛ وگرنه هر کاربری می‌توانست خودش را ادمین کند.
    ///
    /// <para>
    /// ⚠️ نقش ساخته‌شده را برمی‌گرداند و به مجموعه اضافه نمی‌کند: ثبت آن با
    /// مخزن انجام می‌شود تا EF آن را قطعاً <c>Added</c> ببیند. اگر فقط به
    /// مجموعه اضافه شود، EF با کلید از پیش تعیین‌شده آن را <c>Modified</c>
    /// فرض می‌کند و SaveChanges با خطای همزمانی (۰ ردیف) می‌شکند.
    /// </para>
    /// </summary>
    public UserRole CompleteProfile(string? roleKey, string? fullName, DateTime nowUtc,
        string? firstName = null, string? lastName = null)
    {
        if (ProfileCompleted)
            throw new DomainException(UserMessages.Get("auth.profileAlreadyCompleted"));

        if (!Roles.IsSelfSelectable(roleKey))
            throw new AppValidationException(UserMessages.Get("auth.roleNotAllowed"));

        var name = (fullName ?? string.Empty).Trim();
        if (name.Length < 3)
            throw new AppValidationException(UserMessages.Get("auth.validation.fullNameMinLength"));
        if (name.Length > 200)
            throw new AppValidationException(UserMessages.Get("auth.validation.fullNameMaxLength"));

        FirstName = string.IsNullOrWhiteSpace(firstName) ? null : firstName.Trim();
        LastName = string.IsNullOrWhiteSpace(lastName) ? null : lastName.Trim();
        FullName = name;
        ProfileCompletedAt = nowUtc;
        UpdatedAt = nowUtc;

        return new UserRole
        {
            UserId = Id,
            Role = roleKey!,
            Status = roleKey == Roles.User ? UserRoleStatuses.Active : UserRoleStatuses.Pending,
            RequestedAt = nowUtc,
        };
    }

    /// <summary>
    /// ویرایش نام نمایشی از پروفایل — <c>PUT /api/auth/me</c>.
    ///
    /// <para>
    /// ⚠️ فقط نام؛ موبایل از مسیر «تغییر حساس» می‌رود و نقش/ایمیل از این
    /// مسیر قابل تغییر نیست تا ارتقای دسترسی یا ربودن حساب ممکن نشود.
    /// </para>
    /// </summary>
    public void UpdateDisplayName(string? fullName, DateTime nowUtc)
    {
        var name = (fullName ?? string.Empty).Trim();

        if (name.Length < 3)
            throw new AppValidationException(UserMessages.Get("auth.validation.fullNameMinLength"));
        if (name.Length > 200)
            throw new AppValidationException(UserMessages.Get("auth.validation.fullNameMaxLength"));

        FullName = name;
        UpdatedAt = nowUtc;
    }

    /// <summary>ثبت ورود موفق — هم در ورود رمزی و هم در ورود OTP.</summary>
    public void RegisterLogin(DateTime nowUtc, string? ipAddress = null)
    {
        LastLoginAt = nowUtc;
        UpdatedAt = nowUtc;
        _ = ipAddress; // در AuditLog ثبت می‌شود، نه روی کاربر (جلوگیری از بازنویسی شواهد)
    }
}

/// <summary>
/// انتساب نقش به کاربر — چند نقش برای یک کاربر مجاز است.
/// کلید نقش به‌صورت snake_case ذخیره می‌شود تا با Claim و مستندات یکی باشد.
/// </summary>
public static class UserRoleStatuses
{
    public const string Pending = "pending";
    public const string Active = "active";
    public const string Inactive = "inactive";

    public static readonly IReadOnlyCollection<string> All = new[] { Pending, Active, Inactive };
}

public class UserRole
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = UserRoleStatuses.Active;
    public DateTime? RequestedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid? ReviewedById { get; set; }
    public string? ReviewNote { get; set; }

    public User? User { get; set; }
}
