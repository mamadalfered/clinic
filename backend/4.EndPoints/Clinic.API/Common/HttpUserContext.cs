using System.Security.Claims;
using Clinic.Core.Common;

namespace Clinic.API.Common;

/// <summary>
/// پیاده‌سازی «کاربر جاری» روی HttpContext.
///
/// <para>
/// ⚠️ شناسهٔ کاربر فقط از Claim خوانده می‌شود. هیچ متدی برای «ست کردن»
/// شناسه از بدنه وجود ندارد — یعنی دور زدن مالکیت از مسیر API ممکن نیست.
/// </para>
/// </summary>
public sealed class HttpUserContext : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public HttpUserContext(IHttpContextAccessor accessor) => _accessor = accessor;

    private HttpContext? Context => _accessor.HttpContext;

    public Guid? UserId
    {
        get
        {
            var raw = Context?.User.FindFirst(AuthClaims.UserId)?.Value;
            return Guid.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? FullName => Context?.User.FindFirst(AuthClaims.FullName)?.Value;

    public string? Email => Context?.User.FindFirst(AuthClaims.Email)?.Value;
    public string? Mobile => Context?.User.FindFirst(AuthClaims.Mobile)?.Value;

    public IReadOnlyCollection<string> Roles =>
        Context?.User.FindAll(AuthClaims.Role).Select(claim => claim.Value).ToArray()
        ?? Array.Empty<string>();

    public IReadOnlyCollection<string> Permissions =>
        Context?.User.FindAll(AuthClaims.Permission).Select(claim => claim.Value).ToArray()
        ?? Array.Empty<string>();

    public bool IsAuthenticated => Context?.User.Identity?.IsAuthenticated == true;

    public string? IpAddress
    {
        get
        {
            var context = Context;
            if (context is null) return null;

            /* ⚠️ پس از UseForwardedHeaders، RemoteIpAddress همان IP واقعی
               کاربر است. هدر خام X-Forwarded-For را مستقیم نخوان؛ کاربر
               می‌تواند آن را جعل کند. */
            return context.Connection.RemoteIpAddress?.ToString();
        }
    }

    public string? UserAgent
    {
        get
        {
            var agent = Context?.Request.Headers.UserAgent.ToString();
            if (string.IsNullOrWhiteSpace(agent)) return null;

            // جلوگیری از ذخیرهٔ هدر بسیار بلند در حسابرسی
            return agent.Length <= 512 ? agent : agent[..512];
        }
    }

    public bool HasPermission(string permission) =>
        !string.IsNullOrWhiteSpace(permission)
        && Permissions.Contains(permission, StringComparer.Ordinal);

    /// <summary>کمکی برای Claimهای مبتنی بر <see cref="ClaimsIdentity"/> استاندارد.</summary>
    public string? FindStandardNameIdentifier() =>
        Context?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
}
