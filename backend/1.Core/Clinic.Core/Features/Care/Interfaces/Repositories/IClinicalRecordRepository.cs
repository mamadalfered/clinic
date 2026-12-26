using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

/// <summary>دسترسی به اجزای پروندهٔ ساخت‌یافتهٔ بیمار (آلرژی/بیماری/سابقه/پیوست).</summary>
public interface IClinicalRecordRepository
{
    Task<IReadOnlyList<PatientAllergy>> ListAllergiesAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task AddAllergyAsync(PatientAllergy allergy, CancellationToken cancellationToken = default);
    Task<bool> RemoveAllergyAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientCondition>> ListConditionsAsync(Guid patientId, bool activeOnly, CancellationToken cancellationToken = default);
    Task<PatientCondition?> GetConditionAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddConditionAsync(PatientCondition condition, CancellationToken cancellationToken = default);
    Task<bool> RemoveConditionAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientFamilyHistory>> ListFamilyHistoriesAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task AddFamilyHistoryAsync(PatientFamilyHistory history, CancellationToken cancellationToken = default);
    Task<bool> RemoveFamilyHistoryAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PatientAttachment>> ListAttachmentsAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<PatientAttachment?> GetAttachmentAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAttachmentAsync(PatientAttachment attachment, CancellationToken cancellationToken = default);
    Task<bool> RemoveAttachmentAsync(Guid id, CancellationToken cancellationToken = default);
}
