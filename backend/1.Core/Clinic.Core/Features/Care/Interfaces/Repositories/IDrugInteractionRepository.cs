using Clinic.Core.Features.Care.Entities;

namespace Clinic.Core.Features.Care.Interfaces.Repositories;

/// <summary>دسترسی به قوانین تداخل دارویی.</summary>
public interface IDrugInteractionRepository
{
    Task<IReadOnlyList<DrugInteractionRule>> ListActiveAsync(CancellationToken cancellationToken = default);
    Task AddAsync(DrugInteractionRule rule, CancellationToken cancellationToken = default);
}
