using System.Security.Cryptography;
using System.Text;

namespace Clinic.API.Common;

/// <summary>اعتبارسنجی کلید پنل تست OTP؛ جدا از کنترلر تا کنترلر فقط هماهنگ‌کننده بماند.</summary>
public static class TestOtpKeyPolicy
{
    public static bool IsValid(IConfiguration configuration, string? provided)
    {
        var expected = configuration["Otp:TestPanelKey"];
        if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrWhiteSpace(provided))
            return false;

        var a = Encoding.UTF8.GetBytes(expected);
        var b = Encoding.UTF8.GetBytes(provided);
        if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b))
            return false;

        var validUntilRaw = configuration["Otp:TestPanelKeyValidUntil"];
        return !DateTimeOffset.TryParse(validUntilRaw, out var validUntil)
               || validUntil > DateTimeOffset.UtcNow;
    }
}
