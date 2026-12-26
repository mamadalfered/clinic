using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>فاکتورهای یک بیمار.</summary>
public sealed class ListPatientInvoicesUseCase
{
    private readonly IInvoiceRepository _invoices;
    private readonly IPatientRepository _patients;
    private readonly ICurrentUser _currentUser;

    public ListPatientInvoicesUseCase(IInvoiceRepository invoices, IPatientRepository patients, ICurrentUser currentUser)
    {
        _invoices = invoices;
        _patients = patients;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<InvoiceDto>> ExecuteAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.BillingRead);
        _ = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");
        var invoices = await _invoices.ListByPatientAsync(patientId, cancellationToken);
        return invoices.Select(CareMapper.ToDto).ToList();
    }
}
