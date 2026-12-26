namespace Clinic.Core.Common;

/// <summary>
/// «کاربر جاری» به‌شکل مستقل از ASP.NET Core.
///
/// <para>
/// چرا این abstraction لازم است: لایهٔ Application نباید <c>HttpContext</c>
/// بشناسد، ولی برای بررسی مالکیت و نوشتن حسابرسی به شناسهٔ کاربر نیاز دارد.
/// پیاده‌سازی در API است (<c>HttpUserContext</c>) و در DI ثبت می‌شود.
/// </para>
///
/// <para>
/// ⚠️ <see cref="UserId"/> فقط از توکن خوانده می‌شود، هرگز از بدنهٔ درخواست؛
/// وگرنه هر کاربری می‌توانست به نام دیگری عمل کند.
/// </para>
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? FullName { get; }
    string? Email { get; }
    string? Mobile { get; }
    IReadOnlyCollection<string> Roles { get; }
    IReadOnlyCollection<string> Permissions { get; }
    bool IsAuthenticated { get; }
    string? IpAddress { get; }
    string? UserAgent { get; }

    bool HasPermission(string permission);
}
