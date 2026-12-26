using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>افزودن بیمار به لیست انتظار یک پزشک برای تاریخ دلخواه.</summary>
public sealed class AddWaitlistUseCase
{
    private readonly IWaitlistRepository _waitlist;
    private readonly IPatientRepository _patients;
    private readonly IDoctorRepository _doctors;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AddWaitlistUseCase(IWaitlistRepository waitlist, IPatientRepository patients,
        IDoctorRepository doctors, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _waitlist = waitlist;
        _patients = patients;
        _doctors = doctors;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<WaitlistEntryDto> ExecuteAsync(AddWaitlistRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        var patient = await _patients.GetByIdAsync(request.PatientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");
        var doctor = await _doctors.GetByIdAsync(request.DoctorId, cancellationToken)
            ?? throw new NotFoundException("پزشک پیدا نشد.");

        if (await _waitlist.ExistsActiveAsync(request.PatientId, request.DoctorId,
                request.PreferredDateUtc, cancellationToken))
            throw new AppValidationException("این بیمار قبلاً برای همین پزشک و تاریخ در انتظار است.");

        var entry = WaitlistEntry.Create(request.PatientId, request.DoctorId, request.ServiceId,
            request.PreferredDateUtc, request.Note, DateTime.UtcNow);

        await _waitlist.AddAsync(entry, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(entry, patient.FullName, doctor.FullName);
    }
}
