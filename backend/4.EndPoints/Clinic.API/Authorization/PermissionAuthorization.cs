using Clinic.Core.Common.Security;
using Microsoft.AspNetCore.Authorization;

namespace Clinic.API.Authorization;

/// <summary>الزام «این مجوز را داشته باش» — تولیدشده از کاتالوگ مجوزها.</summary>
public sealed class PermissionRequirement : IAuthorizationRequirement
{
    public PermissionRequirement(string permission) => Permission = permission;

    public string Permission { get; }
}

/// <summary>
/// بررسی مجوز بر اساس Claim توکن.
///
/// <para>
/// ⚠️ عمداً از <c>RequireRole</c> استفاده نمی‌کنیم. مجوز به «نقش» گره نمی‌خورد؛
/// نقش فقط مجموعه‌ای از مجوزهاست و می‌تواند بدون تغییر کد عوض شود.
/// </para>
/// </summary>
public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
            return Task.CompletedTask;

        var hasPermission = context.User.Claims.Any(claim =>
            claim.Type == Core.Common.AuthClaims.Permission
            && string.Equals(claim.Value, requirement.Permission, StringComparison.Ordinal));

        if (hasPermission)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}

/// <summary>
/// ثبت خودکار یک Policy برای هر کلید مجوز.
///
/// <para>
/// ⚠️ اگر کلید مجوزی در <see cref="PermissionKeys.All"/> نباشد، Policy آن هم
/// ثبت نمی‌شود؛ و استفاده از آن در <c>[Authorize]</c> در زمان اجرا خطا
/// می‌دهد. پس هر مجوز تازه باید در کاتالوگ هم اضافه شود.
/// </para>
/// </summary>
public static class AuthorizationPolicyExtensions
{
    public static void AddPermissionPolicies(this AuthorizationOptions options)
    {
        foreach (var permission in PermissionKeys.All)
        {
            options.AddPolicy(PermissionKeys.PolicyPrefix + permission,
                policy => policy.RequireAuthenticatedUser()
                    .AddRequirements(new PermissionRequirement(permission)));
        }
    }
}
