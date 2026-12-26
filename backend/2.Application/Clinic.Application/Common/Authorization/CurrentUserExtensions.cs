using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Application.Common.Authorization;

/// <summary>
/// کمک‌کننده‌های «کاربر جاری» برای UseCaseها.
///
/// <para>
/// ⚠️ چرا این‌جا و نه در Controller: بررسی مالکیت/مجوز بخشی از قاعدهٔ دامنه
/// است. اگر Controller آن را انجام دهد، هر Endpoint تازه باید دوباره یادش
/// باشد و یکی از آن‌ها فراموش می‌شود.
/// </para>
/// </summary>
public static class CurrentUserExtensions
{
    public static Guid RequireUserId(this ICurrentUser currentUser) =>
        currentUser.UserId ?? throw new UnauthorizedException(
            "برای انجام این عملیات باید وارد حساب خود شوید.");

    public static Guid RequirePermission(this ICurrentUser currentUser, string permission)
    {
        var userId = currentUser.RequireUserId();

        if (!currentUser.HasPermission(permission))
            throw new ForbiddenException("شما مجوز انجام این عملیات را ندارید.");

        return userId;
    }

    /// <summary>
    /// مالک یا دارندهٔ مجوز مدیر — الگوی مشترک همهٔ منابع کاربرساخته.
    /// </summary>
    public static Guid RequireOwnerOr(this ICurrentUser currentUser, Guid ownerId,
        string managePermission)
    {
        var userId = currentUser.RequireUserId();

        if (ownerId != userId && !currentUser.HasPermission(managePermission))
            throw new ForbiddenException("این منبع متعلق به شما نیست.");

        return userId;
    }
}
