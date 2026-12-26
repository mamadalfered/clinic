using Clinic.Core.Common.Localization;
using Clinic.Core.Exceptions;

namespace Clinic.Application.Common.Helpers;

/// <summary>قواعد مشترک تصمیم‌های بازبینی: دلیل برای تصمیم منفی اجباری است.</summary>
public static class ModerationGuard
{
    public static string RequireReasonWhenNegative(string? decision, string? reason)
    {
        var normalized = (decision ?? string.Empty).Trim().ToLowerInvariant();
        var value = (reason ?? string.Empty).Trim();

        var negative = normalized is "reject" or "rejected" or "suspended"
            or "suspend" or "archived" or "archive" or "inactive";

        if (negative && value.Length < 5)
            throw new AppValidationException(UserMessages.Get("moderation.reasonRequired"));

        return value;
    }
}
