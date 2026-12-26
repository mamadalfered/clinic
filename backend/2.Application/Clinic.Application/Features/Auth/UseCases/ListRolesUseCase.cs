using Clinic.Application.Features.Auth.DTOs;
using Clinic.Core.Common.Constants;

namespace Clinic.Application.Features.Auth.UseCases;

/// <summary>
/// کاتالوگ نقش‌های قابل انتخاب — <c>GET /api/auth/roles</c>.
///
/// <para>
/// ⚠️ این فهرست از <see cref="Roles.SelfSelectable"/> می‌آید، نه از یک آرایهٔ
/// دستی در فرانت؛ وگرنه با اضافه‌شدن نقش، UI عقب می‌ماند.
/// </para>
/// </summary>
public sealed class ListRolesUseCase
{
    private static readonly IReadOnlyDictionary<string, (string Label, string Description)> Copy =
        new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            [Roles.User] = ("بیمار", "رزرو نوبت و مشاهدهٔ نوبت‌های خود."),
        };

    public IReadOnlyList<RoleOptionDto> Execute() =>
        Roles.SelfSelectable
            .Select(role => new RoleOptionDto
            {
                Key = role,
                Label = Roles.Label(role),
                Description = Copy.TryGetValue(role, out var copy) ? copy.Description : string.Empty,
            })
            .ToList();
}
