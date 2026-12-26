using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ساخت فاکتور برای یک بیمار (از یک نوبت یا یک خدمت). مبلغ از سرور.</summary>
public sealed class CreateInvoiceUseCase
{
    private readonly IInvoiceRepository _invoices;
    private readonly IPatientRepository _patients;
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IClinicServiceRepository _services;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public CreateInvoiceUseCase(IInvoiceRepository invoices, IPatientRepository patients,
        IClinicAppointmentRepository appointments, IClinicServiceRepository services,
        IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _invoices = invoices;
        _patients = patients;
        _appointments = appointments;
        _services = services;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<InvoiceDto> ExecuteAsync(Guid patientId, CreateInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequirePermission(PermissionKeys.BillingWrite);
        _ = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");

        string description;
        decimal unitPrice;
        Guid? serviceId;

        if (request.AppointmentId is { } appointmentId && appointmentId != Guid.Empty)
        {
            var appointment = await _appointments.GetByIdAsync(appointmentId, cancellationToken)
                ?? throw new NotFoundException("نوبت پیدا نشد.");
            if (appointment.PatientId != patientId)
                throw new AppValidationException("این نوبت متعلق به این بیمار نیست.");
            serviceId = appointment.ServiceId;
            unitPrice = appointment.Fee;
            description = string.IsNullOrWhiteSpace(appointment.Note) ? "ویزیت" : appointment.Note;
            if (serviceId is { } sid)
            {
                var service = await _services.GetByIdAsync(sid, cancellationToken);
                if (service is not null) description = service.Name;
            }
        }
        else if (request.ServiceId is { } serviceId2 && serviceId2 != Guid.Empty)
        {
            var service = await _services.GetByIdAsync(serviceId2, cancellationToken)
                ?? throw new NotFoundException("خدمت پیدا نشد.");
            serviceId = service.Id;
            unitPrice = service.Price;
            description = service.Name;
        }
        else
        {
            throw new AppValidationException("برای فاکتور، نوبت یا خدمت لازم است.");
        }

        var number = $"INV{DateTime.UtcNow:yyMMddHHmmssfff}";
        var invoice = Invoice.Create(patientId, request.AppointmentId, number,
            new[] { new InvoiceItemInput(description, serviceId, 1, unitPrice) },
            request.Discount, request.Note, DateTime.UtcNow);

        await _invoices.AddAsync(invoice, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(invoice);
    }
}
