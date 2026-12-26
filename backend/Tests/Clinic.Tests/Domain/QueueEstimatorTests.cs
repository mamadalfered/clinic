using Clinic.Core.Features.Care.Entities;

namespace Clinic.Tests.Domain;

/// <summary>تخمین‌زنندهٔ زمان انتظار (غیر-AI) — قفل رگرسیون.</summary>
public sealed class QueueEstimatorTests
{
    [Fact]
    public void Average_falls_back_when_no_actuals()
    {
        Assert.Equal(QueueEstimator.DefaultConsultMinutes,
            QueueEstimator.AverageConsultMinutes(new int?[] { null, 0 }));
    }

    [Fact]
    public void Average_uses_completed_durations()
    {
        Assert.Equal(8, QueueEstimator.AverageConsultMinutes(new int?[] { 6, 8, 10 }));
    }

    [Fact]
    public void Estimate_adds_current_remaining_and_changeover_per_person()
    {
        // 5 دقیقه ویزیت فعلی + 2 نفر جلوتر، هرکدام 8 دقیقه ویزیت + 2 جابه‌جایی
        var wait = QueueEstimator.EstimateWaitMinutes(5, new[] { 8, 8 });
        Assert.Equal(5 + (8 + 2) + (8 + 2), wait);
    }

    [Fact]
    public void Estimate_first_in_queue_only_counts_current()
    {
        Assert.Equal(5, QueueEstimator.EstimateWaitMinutes(5, Array.Empty<int>()));
        Assert.Equal(0, QueueEstimator.EstimateWaitMinutes(0, Array.Empty<int>()));
    }
}
