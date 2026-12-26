using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ثبت سابقهٔ بارداری برای بیمار.</summary>
public sealed class CreatePregnancyUseCase
{
    private readonly IPatientRepository _patients;
    private readonly IDoctorRepository _doctors;
    private readonly ISpecialtyRepository _specialty;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreatePregnancyUseCase(IPatientRepository patients, IDoctorRepository doctors,
        ISpecialtyRepository specialty, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _patients = patients;
        _doctors = doctors;
        _specialty = specialty;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PregnancyDto> ExecuteAsync(Guid patientId, PregnancyRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        _ = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");
        var doctor = await _doctors.GetByIdAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        var record = PregnancyRecord.Create(patientId, doctor.Id, request.LmpDate, request.Edd,
            request.Note, DateTime.UtcNow);

        await _specialty.AddPregnancyAsync(record, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(record);
    }
}
