using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ثبت گزارش سونوگرافی/تصویربرداری برای بیمار.</summary>
public sealed class AddUltrasoundUseCase
{
    private readonly IPatientRepository _patients;
    private readonly ISpecialtyRepository _specialty;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AddUltrasoundUseCase(IPatientRepository patients, ISpecialtyRepository specialty,
        IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _patients = patients;
        _specialty = specialty;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<UltrasoundDto> ExecuteAsync(Guid patientId, UltrasoundRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        _ = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");

        var report = UltrasoundReport.Create(patientId, request.EncounterId, request.Region,
            request.Findings, request.Impression, request.ExaminedAt ?? DateTime.UtcNow, DateTime.UtcNow);

        await _specialty.AddUltrasoundAsync(report, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(report);
    }
}
