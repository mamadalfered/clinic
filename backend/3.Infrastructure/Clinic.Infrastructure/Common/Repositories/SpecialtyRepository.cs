using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>مخزن ماژول‌های تخصصی بالینی (دندان/بارداری/سونو) — بدون SaveChanges.</summary>
public sealed class SpecialtyRepository : ISpecialtyRepository
{
    private readonly AppDbContext _context;

    public SpecialtyRepository(AppDbContext context) => _context = context;

    // ---------- دندون‌نگاری ----------
    public async Task AddDentalAsync(DentalChartEntry entry, CancellationToken cancellationToken = default) =>
        await _context.DentalChartEntries.AddAsync(entry, cancellationToken);

    public async Task<IReadOnlyList<DentalChartEntry>> ListDentalAsync(Guid encounterId, CancellationToken cancellationToken = default) =>
        await _context.DentalChartEntries.AsNoTracking()
            .Where(entry => entry.EncounterId == encounterId)
            .OrderBy(entry => entry.ToothNumber)
            .ToListAsync(cancellationToken);

    public async Task<bool> RemoveDentalAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entry = await _context.DentalChartEntries.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (entry is null) return false;
        _context.DentalChartEntries.Remove(entry);
        return true;
    }

    // ---------- بارداری ----------
    public async Task AddPregnancyAsync(PregnancyRecord record, CancellationToken cancellationToken = default) =>
        await _context.PregnancyRecords.AddAsync(record, cancellationToken);

    // tracked: SetStatus روی نتیجه باید ذخیره شود.
    public Task<PregnancyRecord?> GetPregnancyAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.PregnancyRecords.FirstOrDefaultAsync(record => record.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PregnancyRecord>> ListPregnanciesAsync(Guid patientId, CancellationToken cancellationToken = default) =>
        await _context.PregnancyRecords.AsNoTracking()
            .Where(record => record.PatientId == patientId)
            .OrderByDescending(record => record.Edd)
            .ToListAsync(cancellationToken);

    public async Task AddPrenatalAsync(PrenatalVisit visit, CancellationToken cancellationToken = default) =>
        await _context.PrenatalVisits.AddAsync(visit, cancellationToken);

    public async Task<IReadOnlyList<PrenatalVisit>> ListPrenatalAsync(Guid pregnancyId, CancellationToken cancellationToken = default) =>
        await _context.PrenatalVisits.AsNoTracking()
            .Where(visit => visit.PregnancyId == pregnancyId)
            .OrderBy(visit => visit.VisitDate)
            .ToListAsync(cancellationToken);

    // ---------- سونوگرافی ----------
    public async Task AddUltrasoundAsync(UltrasoundReport report, CancellationToken cancellationToken = default) =>
        await _context.UltrasoundReports.AddAsync(report, cancellationToken);

    public async Task<IReadOnlyList<UltrasoundReport>> ListUltrasoundAsync(Guid patientId, CancellationToken cancellationToken = default) =>
        await _context.UltrasoundReports.AsNoTracking()
            .Where(report => report.PatientId == patientId)
            .OrderByDescending(report => report.ExaminedAt)
            .ToListAsync(cancellationToken);

    public async Task<bool> RemoveUltrasoundAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var report = await _context.UltrasoundReports.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (report is null) return false;
        _context.UltrasoundReports.Remove(report);
        return true;
    }
}
