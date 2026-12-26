using Clinic.Application.Common.Authorization;
using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// فهرست نوبت‌ها در یک بازه (روزانه) با فیلتر پزشک — پایهٔ صفحهٔ پذیرش منشی.
///
/// <para>
/// ⚠️ بازه باید از فرانت به UTC داده شود؛ تبدیل تاریخ شمسی/محلی به UTC کار
/// فرانت است تا کلینیک در منطقهٔ زمانی دیگری هم درست کار کند.
/// </para>
/// </summary>
public sealed class ListAppointmentsUseCase
{
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IDoctorRepository _doctors;
    private readonly IPatientRepository _patients;
    private readonly IClinicServiceRepository _services;
    private readonly ICurrentUser _currentUser;

    public ListAppointmentsUseCase(IClinicAppointmentRepository appointments, IDoctorRepository doctors,
        IPatientRepository patients, IClinicServiceRepository services, ICurrentUser currentUser)
    {
        _appointments = appointments;
        _doctors = doctors;
        _patients = patients;
        _services = services;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<AppointmentDto>> ExecuteAsync(Guid? doctorId, DateTime? fromUtc,
        DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareRead);

        var items = await _appointments.ListAsync(doctorId, fromUtc, toUtc, cancellationToken);

        if (items.Count == 0)
            return Array.Empty<AppointmentDto>();

        /* ⚠️ نام پزشک/بیمار/خدمت در فهرست لازم است؛ سه کوئری دسته‌ای بهتر از
           N+1 داخل حلقه است. */
        var doctors = (await _doctors.ListAsync(null, false, cancellationToken))
            .ToDictionary(doctor => doctor.Id);
        var services = (await _services.ListAsync(null, false, cancellationToken))
            .ToDictionary(service => service.Id);

        var patients = new Dictionary<Guid, Patient>();
        foreach (var patientId in items.Select(item => item.PatientId).Distinct())
        {
            var patient = await _patients.GetByIdAsync(patientId, cancellationToken);
            if (patient is not null)
                patients[patient.Id] = patient;
        }

        var result = new List<AppointmentDto>(items.Count);
        foreach (var item in items)
        {
            if (!doctors.TryGetValue(item.DoctorId, out var doctor) ||
                !patients.TryGetValue(item.PatientId, out var patient))
                continue;

            ClinicService? service = null;
            if (item.ServiceId is { } serviceId)
                services.TryGetValue(serviceId, out service);

            var dto = CareMapper.ToDto(item, doctor, patient, service);
            if (!_currentUser.HasPermission(PermissionKeys.CarePii))
                dto.PatientMobile = Pii.Mask(dto.PatientMobile, false);
            result.Add(dto);
        }

        return result;
    }
}
