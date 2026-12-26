namespace Clinic.Core.Features.Care.Entities;

/// <summary>
/// تخمین‌زنندهٔ زمان انتظار (غیر-AI): میانگین متحرک مدت ویزیت‌های انجام‌شدهٔ همان
/// پزشک + زمان جابه‌جایی. قابل‌تست و بدون وابستگی.
/// </summary>
public static class QueueEstimator
{
    public const int DefaultConsultMinutes = 5;
    public const int ChangeoverMinutes = 2;

    /// <summary>میانگین مدت ویزیت از مقادیر واقعی؛ در نبود داده، مقدار پیش‌فرض.</summary>
    public static int AverageConsultMinutes(IEnumerable<int?> actualMinutes, int fallback = DefaultConsultMinutes)
    {
        var values = actualMinutes.Where(a => a is > 0).Select(a => a!.Value).ToList();
        return values.Count == 0 ? fallback : (int)Math.Round(values.Average());
    }

    /// <summary>
    /// تخمین دقیقه تا صدا زدن: زمان باقی‌ماندهٔ ویزیت فعلی + مجموع (مدت + جابه‌جایی)
    /// همهٔ بیمارانی که جلوتر در صف‌اند.
    /// </summary>
    public static int EstimateWaitMinutes(int currentRemainingMinutes, IEnumerable<int> aheadConsultMinutes)
    {
        var total = Math.Max(0, currentRemainingMinutes);
        foreach (var consult in aheadConsultMinutes)
            total += Math.Max(1, consult) + ChangeoverMinutes;
        return total;
    }
}
