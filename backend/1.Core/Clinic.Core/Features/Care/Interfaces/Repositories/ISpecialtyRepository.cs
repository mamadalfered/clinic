using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

/// <summary>
/// مخزن ماژول‌های تخصصی بالینی: دندون‌نگاری، بارداری/مراقبت و سونوگرافی.
/// ⚠️ با کاتالوگ تخصص‌ها (<see cref="IClinicSpecialtyRepository"/>) متفاوت است.
/// </summary>
public interface ISpecialtyRepository
{
    // ---------- دندون‌نگاری (روی ویزیت) ----------
    Task AddDentalAsync(DentalChartEntry entry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DentalChartEntry>> ListDentalAsync(Guid encounterId, CancellationToken cancellationToken = default);
    Task<bool> RemoveDentalAsync(Guid id, CancellationToken cancellationToken = default);

    // ---------- بارداری (روی بیمار) ----------
    Task AddPregnancyAsync(PregnancyRecord record, CancellationToken cancellationToken = default);
    Task<PregnancyRecord?> GetPregnancyAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PregnancyRecord>> ListPregnanciesAsync(Guid patientId, CancellationToken cancellationToken = default);

    // ---------- ویزیت مراقبت بارداری ----------
    Task AddPrenatalAsync(PrenatalVisit visit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PrenatalVisit>> ListPrenatalAsync(Guid pregnancyId, CancellationToken cancellationToken = default);

    // ---------- سونوگرافی (روی بیمار) ----------
    Task AddUltrasoundAsync(UltrasoundReport report, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UltrasoundReport>> ListUltrasoundAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<bool> RemoveUltrasoundAsync(Guid id, CancellationToken cancellationToken = default);
}
