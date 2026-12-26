using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// ثبت پرداخت. برای نقدی/کارتی/اعتباری → فوری `paid`؛ برای آنلاین `pending`
/// (تأیید در callback). اگر به فاکتور وصل باشد، وضعیت فاکتور به‌روز می‌شود؛
/// اگر بیعانهٔ نوبت باشد، نوبت تأیید می‌شود؛ اگر اعتبار باشد از کیف پول کسر می‌شود.
/// </summary>
public sealed class RecordPaymentUseCase
{
    private readonly IPaymentRepository _payments;
    private readonly IInvoiceRepository _invoices;
    private readonly IPatientRepository _patients;
    private readonly IClinicAppointmentRepository _appointments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public RecordPaymentUseCase(IPaymentRepository payments, IInvoiceRepository invoices,
        IPatientRepository patients, IClinicAppointmentRepository appointments, IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _payments = payments;
        _invoices = invoices;
        _patients = patients;
        _appointments = appointments;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PaymentDto> ExecuteAsync(Guid patientId, RecordPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequirePermission(PermissionKeys.BillingWrite);
        var patient = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");
        if (request.Amount <= 0)
            throw new AppValidationException("مبلغ پرداخت باید مثبت باشد.");

        Invoice? invoice = null;
        if (request.InvoiceId is { } invoiceId && invoiceId != Guid.Empty)
        {
            invoice = await _invoices.GetByIdAsync(invoiceId, cancellationToken)
                ?? throw new NotFoundException("فاکتور پیدا نشد.");
            if (invoice.PatientId != patientId)
                throw new AppValidationException("این فاکتور متعلق به این بیمار نیست.");
            if (request.Amount > invoice.Remaining)
                throw new AppValidationException("مبلغ بیشتر از باقی‌ماندهٔ فاکتور است.");
        }

        if (request.Method == PaymentMethods.Credit)
            patient.UseCredit(request.Amount, DateTime.UtcNow);

        var payment = Payment.Create(patientId, invoice?.Id, request.AppointmentId, request.Amount,
            request.Method, request.IsDeposit, userId, DateTime.UtcNow);

        if (invoice is not null && payment.Status == PaymentStatuses.Paid)
            invoice.ApplyPayment(request.Amount, DateTime.UtcNow);

        if (request.AppointmentId is { } apptId && apptId != Guid.Empty && request.IsDeposit)
        {
            var appointment = await _appointments.GetByIdAsync(apptId, cancellationToken);
            if (appointment is not null && appointment.Status == ClinicAppointmentStatuses.PendingPayment)
                appointment.ConfirmPayment(request.Amount, DateTime.UtcNow);
        }

        await _payments.AddAsync(payment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(payment);
    }
}
