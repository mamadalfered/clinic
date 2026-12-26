using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>صدور نسخه برای یک ویزیت. پزشک نسخه از خود ویزیت گرفته می‌شود.</summary>
public sealed class CreatePrescriptionUseCase
{
    private readonly IPrescriptionRepository _prescriptions;
    private readonly IEncounterRepository _encounters;
    private readonly IDrugInteractionRepository _interactions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreatePrescriptionUseCase(IPrescriptionRepository prescriptions, IEncounterRepository encounters,
        IDrugInteractionRepository interactions, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _prescriptions = prescriptions;
        _encounters = encounters;
        _interactions = interactions;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PrescriptionDto> ExecuteAsync(Guid encounterId, PrescriptionRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var encounter = await _encounters.GetByIdAsync(encounterId, cancellationToken)
            ?? throw new NotFoundException("ویزیت پیدا نشد.");

        var items = (request.Items ?? new List<PrescriptionItemRequest>())
            .Select(i => new PrescriptionItemInput(i.DrugName, i.Dose, i.Frequency, i.DurationDays, i.Instructions, i.RefillsAllowed));

        var prescription = Prescription.Create(encounter.Id, encounter.DoctorId, request.Notes, items, DateTime.UtcNow);

        await _prescriptions.AddAsync(prescription, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = CareMapper.ToDto(prescription);

        // هشدار تداخل دارویی (غیربلاک‌کننده) — رنگ به‌عنوان سیگنال، نه مانع.
        var rules = await _interactions.ListActiveAsync(cancellationToken);
        var found = DrugInteractionRule.Detect(dto.Items.Select(i => i.DrugName).ToList(), rules);
        dto.Interactions = found
            .Select(f => new DrugInteractionDto { DrugA = f.DrugA, DrugB = f.DrugB, Severity = f.Severity, Description = f.Description })
            .ToList();

        return dto;
    }
}
