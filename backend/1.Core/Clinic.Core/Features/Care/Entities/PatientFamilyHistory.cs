using Clinic.Core.Common;
using Clinic.Core.Exceptions;

namespace Clinic.Core.Features.Care.Entities;

/// <summary>سابقهٔ بیماری خانوادگی بیمار (نسبت + بیماری).</summary>
public sealed class PatientFamilyHistory : BaseEntity
{
    public const int RelationMaxLength = 60;
    public const int ConditionMaxLength = 120;

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PatientId { get; private set; }
    public string Relation { get; private set; } = string.Empty;
    public string Condition { get; private set; } = string.Empty;

    private PatientFamilyHistory() { } // EF

    public static PatientFamilyHistory Create(Guid patientId, string? relation, string? condition,
        DateTime nowUtc)
    {
        if (patientId == Guid.Empty)
            throw new AppValidationException("بیمار نامعتبر است.");

        var rel = (relation ?? string.Empty).Trim();
        if (rel.Length is < 2 or > RelationMaxLength)
            throw new AppValidationException($"نسبت باید بین ۲ تا {RelationMaxLength} کاراکتر باشد.");

        var cond = (condition ?? string.Empty).Trim();
        if (cond.Length is < 2 or > ConditionMaxLength)
            throw new AppValidationException($"بیماری باید بین ۲ تا {ConditionMaxLength} کاراکتر باشد.");

        return new PatientFamilyHistory
        {
            PatientId = patientId,
            Relation = rel,
            Condition = cond,
            CreatedAt = nowUtc,
        };
    }
}
