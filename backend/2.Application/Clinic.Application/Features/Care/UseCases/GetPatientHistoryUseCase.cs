using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>پروندهٔ بیمار: مشخصات + تاریخچهٔ همهٔ نوبت‌های او.</summary>
public sealed class GetPatientHistoryUseCase
{
    private readonly IPatientRepository _patients;
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IDoctorRepository _doctors;
    private readonly IClinicServiceRepository _services;
    private readonly ICurrentUser _currentUser;

    public GetPatientHistoryUseCase(IPatientRepository patients,
        IClinicAppointmentRepository appointments, IDoctorRepository doctors,
        IClinicServiceRepository services, ICurrentUser currentUser)
    {
        _patients = patients;
        _appointments = appointments;
        _doctors = doctors;
        _services = services;
        _currentUser = currentUser;
    }

    public async Task<PatientHistoryDto> ExecuteAsync(Guid patientId,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var patient = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");

        var items = await _appointments.ListByPatientAsync(patient.Id, cancellationToken);

        var services = (await _services.ListAsync(null, false, cancellationToken))
            .ToDictionary(service => service.Id);

        var history = new List<AppointmentDto>(items.Count);

        foreach (var item in items)
        {
            var doctor = await _doctors.GetByIdAsync(item.DoctorId, cancellationToken);
            if (doctor is null)
                continue;

            ClinicService? service = null;
            if (item.ServiceId is { } serviceId)
                services.TryGetValue(serviceId, out service);

            history.Add(CareMapper.ToDto(item, doctor, patient, service));
        }

        return new PatientHistoryDto
        {
            Patient = CareMapper.ToDto(patient),
            Appointments = history,
        };
    }
}
