using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

/// <summary>مخزن پروندهٔ ساخت‌یافته — بدون SaveChanges (واحد کار).</summary>
public sealed class ClinicalRecordRepository : IClinicalRecordRepository
{
    private readonly AppDbContext _context;

    public ClinicalRecordRepository(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<PatientAllergy>> ListAllergiesAsync(Guid patientId,
        CancellationToken cancellationToken = default) =>
        await _context.PatientAllergies.AsNoTracking()
            .Where(allergy => allergy.PatientId == patientId)
            .OrderByDescending(allergy => allergy.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task AddAllergyAsync(PatientAllergy allergy, CancellationToken cancellationToken = default) =>
        _context.PatientAllergies.AddAsync(allergy, cancellationToken).AsTask();

    public async Task<bool> RemoveAllergyAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PatientAllergies.FirstOrDefaultAsync(allergy => allergy.Id == id, cancellationToken);
        if (entity is null) return false;
        _context.PatientAllergies.Remove(entity);
        return true;
    }

    public async Task<IReadOnlyList<PatientCondition>> ListConditionsAsync(Guid patientId, bool activeOnly,
        CancellationToken cancellationToken = default) =>
        await _context.PatientConditions.AsNoTracking()
            .Where(condition => condition.PatientId == patientId && (!activeOnly || condition.IsActive))
            .OrderByDescending(condition => condition.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<PatientCondition?> GetConditionAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.PatientConditions.FirstOrDefaultAsync(condition => condition.Id == id, cancellationToken);

    public Task AddConditionAsync(PatientCondition condition, CancellationToken cancellationToken = default) =>
        _context.PatientConditions.AddAsync(condition, cancellationToken).AsTask();

    public async Task<bool> RemoveConditionAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PatientConditions.FirstOrDefaultAsync(condition => condition.Id == id, cancellationToken);
        if (entity is null) return false;
        _context.PatientConditions.Remove(entity);
        return true;
    }

    public async Task<IReadOnlyList<PatientFamilyHistory>> ListFamilyHistoriesAsync(Guid patientId,
        CancellationToken cancellationToken = default) =>
        await _context.PatientFamilyHistories.AsNoTracking()
            .Where(history => history.PatientId == patientId)
            .OrderByDescending(history => history.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task AddFamilyHistoryAsync(PatientFamilyHistory history, CancellationToken cancellationToken = default) =>
        _context.PatientFamilyHistories.AddAsync(history, cancellationToken).AsTask();

    public async Task<bool> RemoveFamilyHistoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PatientFamilyHistories.FirstOrDefaultAsync(history => history.Id == id, cancellationToken);
        if (entity is null) return false;
        _context.PatientFamilyHistories.Remove(entity);
        return true;
    }

    public async Task<IReadOnlyList<PatientAttachment>> ListAttachmentsAsync(Guid patientId,
        CancellationToken cancellationToken = default) =>
        await _context.PatientAttachments.AsNoTracking()
            .Where(attachment => attachment.PatientId == patientId)
            .OrderByDescending(attachment => attachment.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<PatientAttachment?> GetAttachmentAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.PatientAttachments.FirstOrDefaultAsync(attachment => attachment.Id == id, cancellationToken);

    public Task AddAttachmentAsync(PatientAttachment attachment, CancellationToken cancellationToken = default) =>
        _context.PatientAttachments.AddAsync(attachment, cancellationToken).AsTask();

    public async Task<bool> RemoveAttachmentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PatientAttachments.FirstOrDefaultAsync(attachment => attachment.Id == id, cancellationToken);
        if (entity is null) return false;
        _context.PatientAttachments.Remove(entity);
        return true;
    }
}
