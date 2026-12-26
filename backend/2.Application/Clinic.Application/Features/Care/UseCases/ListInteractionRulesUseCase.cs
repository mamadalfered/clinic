using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فهرست قوانین تداخل فعال.</summary>
public sealed class ListInteractionRulesUseCase
{
    private readonly IDrugInteractionRepository _interactions;
    private readonly ICurrentUser _currentUser;

    public ListInteractionRulesUseCase(IDrugInteractionRepository interactions, ICurrentUser currentUser)
    {
        _interactions = interactions;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<DrugInteractionDto>> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);
        var rules = await _interactions.ListActiveAsync(cancellationToken);
        return rules
            .Select(r => new DrugInteractionDto { DrugA = r.DrugA, DrugB = r.DrugB, Severity = r.Severity, Description = r.Description })
            .ToList();
    }
}
