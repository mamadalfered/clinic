namespace Clinic.Application.Features.Auth.DTOs;

using Clinic.Core.Common.Security;
using Clinic.Core.Features.Auth.Entities;

/// <summary>درخواست ورود. رمز فقط در بدنهٔ درخواست می‌آید و هیچ‌جا لاگ نمی‌شود.</summary>
public sealed class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

/// <summary>درخواست تمدید نشست با Refresh Token.</summary>
public sealed class RefreshTokenRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

/// <summary>درخواست خروج. <c>AllDevices</c> همهٔ نشست‌های کاربر را باطل می‌کند.</summary>
public sealed class LogoutRequest
{
    public string? RefreshToken { get; set; }
    public bool AllDevices { get; set; }
}

/// <summary>درخواست کد یک‌بارمصرف — <c>POST /api/auth/otp/request</c>.</summary>
public sealed class RequestOtpRequest
{
    public string Mobile { get; set; } = string.Empty;

    /// <summary><c>login</c> (پیش‌فرض) یا <c>complete-profile</c>.</summary>
    public string? Purpose { get; set; }
}

/// <summary>
/// پاسخ درخواست کد.
/// <para>
/// ⚠️ <c>DevCode</c> فقط در Development پر می‌شود (ADR-015)؛ در تولید این
/// فیلد وجود ندارد و کد فقط با پیامک می‌رود.
/// </para>
/// </summary>
public sealed class OtpChallengeDto
{
    public string Mobile { get; set; } = string.Empty;
    public int ExpiresInSeconds { get; set; }
    public int AttemptsRemaining { get; set; }
    public int CodeLength { get; set; }
    public string? DevCode { get; set; }
}

/// <summary>بررسی کد — <c>POST /api/auth/otp/verify</c>.</summary>
public sealed class VerifyOtpRequest
{
    public string Mobile { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Purpose { get; set; }
}

/// <summary>گزینهٔ نقش برای صفحهٔ تکمیل پروفایل.</summary>
public sealed class RoleOptionDto
{
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// تکمیل پروفایل — انتخاب نقش پس از اولین ورود.
/// <para>
/// <c>OrganizationName</c> فقط برای نقش‌های سازمانی (شرکت/دامداری/sv) معنا
/// دارد و برای بقیه نادیده گرفته می‌شود.
/// </para>
/// </summary>
public sealed class CompleteProfileRequest
{
    public string RoleKey { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? OrganizationName { get; set; }
    public Guid? ProvinceId { get; set; }
    public Guid? CityId { get; set; }
}

/// <summary>درخواست تغییر فیلد حساس (نیازمند تأیید سوپرادمین).</summary>
public sealed class CreateSensitiveChangeRequest
{
    public string FieldKey { get; set; } = string.Empty;
    public string NewValue { get; set; } = string.Empty;
}

/// <summary>نمای درخواست تغییر حساس.</summary>
public sealed class SensitiveChangeDto
{
    public Guid Id { get; set; }
    public string FieldKey { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string NewValue { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

/// <summary>پاسخ احراز هویت — همان چیزی که فرانت ذخیره می‌کند.</summary>
public sealed class AuthResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime RefreshTokenExpiresAt { get; set; }
    public UserDto User { get; set; } = new();
}

/// <summary>
/// نمای کاربر برای فرانت.
/// ⚠️ عمداً هیچ فیلدی از هش رمز یا SecurityStamp ندارد.
/// </summary>
public sealed class UpdateProfileRequest
{
    public string FullName { get; set; } = string.Empty;
}

public sealed class UserDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Mobile { get; set; }

    /// <summary>آیا کاربر نقش خود را انتخاب کرده است؟ (گیت صفحهٔ تکمیل پروفایل)</summary>
    public bool ProfileCompleted { get; set; }

    public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>();
    public IReadOnlyCollection<string> PendingRoles { get; set; } = Array.Empty<string>();
    public IReadOnlyCollection<string> InactiveRoles { get; set; } = Array.Empty<string>();
    public IReadOnlyCollection<string> Permissions { get; set; } = Array.Empty<string>();
}

/// <summary>
/// یک ردیف پنل تست OTP — فقط با کلید تست برگردانده می‌شود.
/// <para>⚠️ Code فقط برای ورود آزمایشی نقش‌هاست؛ در پاسخ عادی OTP هرگز نمی‌آید.</para>
/// </summary>
public sealed class TestOtpDirectoryItemDto
{
    public string Role { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int ExpiresInSeconds { get; set; }
    public int CodeLength { get; set; }
    public DateTime ExpiresAt { get; set; }
    /// <summary>زمان انقضا به میلی‌ثانیهٔ Unix — مستقل از قالب نمایش تاریخ API.</summary>
    public long ExpiresAtUnixMs { get; set; }
}

public static class AuthMapper
{
    public static UserDto ToDto(User user, IReadOnlyCollection<string> permissions) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        FirstName = user.FirstName,
        LastName = user.LastName,
        Email = user.Email,
        Mobile = user.Mobile,
        ProfileCompleted = user.ProfileCompleted,
        Roles = user.RoleKeys,
        PendingRoles = user.PendingRoleKeys,
        InactiveRoles = user.InactiveRoleKeys,
        Permissions = permissions,
    };

    public static SensitiveChangeDto ToDto(SensitiveChangeRequest request) => new()
    {
        Id = request.Id,
        FieldKey = request.FieldKey,
        OldValue = request.OldValue,
        NewValue = request.NewValue,
        Status = request.Status,
        Note = request.Note,
        CreatedAt = request.CreatedAt,
        ReviewedAt = request.ReviewedAt,
    };

    /// <summary>
    /// ساخت پاسخ نشست. مجوزها از کاتالوگ نقش‌ها محاسبه می‌شوند تا با تغییر
    /// نقش (مثلاً در تکمیل پروفایل) توکن تازه مجوز درست داشته باشد.
    /// </summary>
    public static AuthResponse ToAuthResponse(User user, Core.Interfaces.Services.TokenPair tokens) =>
        new()
        {
            AccessToken = tokens.AccessToken,
            AccessTokenExpiresAt = tokens.AccessTokenExpiresAt,
            RefreshToken = tokens.RefreshToken,
            RefreshTokenExpiresAt = tokens.RefreshTokenExpiresAt,
            User = ToDto(user, RolePermissions.ForRoles(user.RoleKeys)),
        };
}
