using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;

namespace Clinic.Application.Features.Care;

/// <summary>کمک‌های مشترک صف.</summary>
internal static class QueueHelper
{
    public static async Task<Patient> ResolvePatientAsync(IPatientRepository patients,
        Guid? patientId, string? fullName, string? mobile, CancellationToken cancellationToken)
    {
        if (patientId is { } id && id != Guid.Empty)
            return await patients.GetByIdAsync(id, cancellationToken)
                ?? throw new NotFoundException("بیمار پیدا نشد.");

        var normalized = Patient.NormalizeMobile(mobile);
        var existing = await patients.GetByMobileAsync(normalized, cancellationToken);
        if (existing is not null)
            return existing;

        var created = Patient.Create(fullName, normalized, null, null, null, null, DateTime.UtcNow);
        await patients.AddAsync(created, cancellationToken);
        return created;
    }
}
