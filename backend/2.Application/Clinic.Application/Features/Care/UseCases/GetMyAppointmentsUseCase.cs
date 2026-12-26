using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// نوبت‌های بیمارِ واردشده. پرونده با موبایلِ claim کاربر جاری پیدا و (در صورت
/// نبود) به حساب او لینک می‌شود؛ اگر پرونده‌ای نباشد فهرست خالی برمی‌گردد.
/// </summary>
public sealed class GetMyAppointmentsUseCase
{
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IPatientRepository _patients;
    private readonly IDoctorRepository _doctors;
    private readonly IClinicServiceRepository _services;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public GetMyAppointmentsUseCase(IClinicAppointmentRepository appointments, IPatientRepository patients,
        IDoctorRepository doctors, IClinicServiceRepository services, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _appointments = appointments;
        _patients = patients;
        _doctors = doctors;
        _services = services;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<AppointmentDto>> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequireUserId();
        var mobile = _currentUser.Mobile;
        if (string.IsNullOrWhiteSpace(mobile))
            return Array.Empty<AppointmentDto>();

        var patient = await _patients.GetByMobileAsync(mobile, cancellationToken);
        if (patient is null)
            return Array.Empty<AppointmentDto>();

        if (patient.UserId is null)
        {
            patient.LinkUser(userId, DateTime.UtcNow);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var items = await _appointments.ListByPatientAsync(patient.Id, cancellationToken);
        if (items.Count == 0)
            return Array.Empty<AppointmentDto>();

        var doctors = (await _doctors.ListAsync(null, false, cancellationToken)).ToDictionary(d => d.Id);
        var services = (await _services.ListAsync(null, false, cancellationToken)).ToDictionary(s => s.Id);

        var result = new List<AppointmentDto>(items.Count);
        foreach (var item in items)
        {
            var doctor = doctors.TryGetValue(item.DoctorId, out var d) ? d : null;
            if (doctor is null) continue;
            ClinicService? service = item.ServiceId is { } sid && services.TryGetValue(sid, out var s) ? s : null;
            result.Add(CareMapper.ToDto(item, doctor, patient, service));
        }

        return result;
    }
}
