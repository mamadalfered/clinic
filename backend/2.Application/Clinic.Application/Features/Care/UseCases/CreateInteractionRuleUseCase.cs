using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ثبت قانون تداخل دارویی جدید (مدیریت دانش دارویی).</summary>
public sealed class CreateInteractionRuleUseCase
{
    private readonly IDrugInteractionRepository _interactions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreateInteractionRuleUseCase(IDrugInteractionRepository interactions, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _interactions = interactions;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<DrugInteractionDto> ExecuteAsync(InteractionRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var rule = DrugInteractionRule.Create(request.DrugA, request.DrugB, request.Severity,
            request.Description, DateTime.UtcNow);
        await _interactions.AddAsync(rule, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new DrugInteractionDto
        {
            DrugA = rule.DrugA,
            DrugB = rule.DrugB,
            Severity = rule.Severity,
            Description = rule.Description,
        };
    }
}
