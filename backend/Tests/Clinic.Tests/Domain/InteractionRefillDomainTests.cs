using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Exceptions;

namespace Clinic.Tests.Domain;

/// <summary>رفتار دامنهٔ تداخل دارویی و تکرار نسخه (قفل رگرسیون).</summary>
public sealed class InteractionRefillDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Detect_matches_pair_case_and_order_insensitive()
    {
        var rule = DrugInteractionRule.Create("Warfarin", "Aspirin", InteractionSeverities.Severe, "خونریزی", Now);
        var found = DrugInteractionRule.Detect(new[] { "aspirin 300mg", "warfarin 5mg" }, new[] { rule });
        Assert.Single(found);
        Assert.Equal(InteractionSeverities.Severe, found[0].Severity);
    }

    [Fact]
    public void Detect_no_false_positive_for_single_drug()
    {
        var rule = DrugInteractionRule.Create("warfarin", "aspirin", InteractionSeverities.Moderate, null, Now);
        var found = DrugInteractionRule.Detect(new[] { "warfarin" }, new[] { rule });
        Assert.Empty(found);
    }

    [Fact]
    public void Create_rejects_same_drug_pair() =>
        Assert.Throws<AppValidationException>(() =>
            DrugInteractionRule.Create("Aspirin", "  aspirin ", InteractionSeverities.Mild, null, Now));

    [Fact]
    public void Refill_respects_allowed_count()
    {
        var prescription = Prescription.Create(Guid.NewGuid(), Guid.NewGuid(), null,
            new[] { new PrescriptionItemInput("متفورمین", "500mg", "روزی دو بار", 30, null, 2) }, Now);
        var item = prescription.Items[0];

        Assert.True(item.CanRefill);
        prescription.IssueRefill(item.Id, Now);
        Assert.Equal(1, item.RefillsUsed);
        prescription.IssueRefill(item.Id, Now);
        Assert.False(item.CanRefill);
        Assert.Throws<DomainException>(() => prescription.IssueRefill(item.Id, Now));
    }

    [Fact]
    public void Create_rejects_refills_over_limit() =>
        Assert.Throws<AppValidationException>(() =>
            Prescription.Create(Guid.NewGuid(), Guid.NewGuid(), null,
                new[] { new PrescriptionItemInput("دارو", "1", "2", 3, null, 99) }, Now));
}
