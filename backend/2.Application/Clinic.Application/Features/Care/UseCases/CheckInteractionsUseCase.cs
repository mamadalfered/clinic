using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>بررسی تداخل دارویی روی مجموعه‌ای از نام داروها (بدون ذخیره).</summary>
public sealed class CheckInteractionsUseCase
{
    private readonly IDrugInteractionRepository _interactions;
    private readonly ICurrentUser _currentUser;

    public CheckInteractionsUseCase(IDrugInteractionRepository interactions, ICurrentUser currentUser)
    {
        _interactions = interactions;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DrugInteractionDto>> ExecuteAsync(IReadOnlyList<string> drugNames,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var rules = await _interactions.ListActiveAsync(cancellationToken);
        var found = DrugInteractionRule.Detect(drugNames ?? new List<string>(), rules);
        return found
            .Select(f => new DrugInteractionDto { DrugA = f.DrugA, DrugB = f.DrugB, Severity = f.Severity, Description = f.Description })
            .ToList();
    }
}
