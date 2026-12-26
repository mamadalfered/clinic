using Clinic.Core.Interfaces.Services;

namespace Clinic.Infrastructure.Features.Auth.Services;

/// <summary>
/// هش رمز با BCrypt.
///
/// <para>
/// ⚠️ چرا BCrypt و نه SHA-256: هش‌های عمومی (SHA/MD5) برای رمز مناسب نیستند
/// چون سریع‌اند و با GPU میلیاردها حدس در ثانیه زده می‌شود. BCrypt عمداً
/// کند است و برای هر رمز Salt جدا می‌سازد.
/// </para>
///
/// <para>
/// Work Factor = ۱۲ یعنی هر هش چند صد میلی‌ثانیه طول می‌کشد. اگر عدد را
/// بالا ببری، ورود کندتر و حمله سخت‌تر می‌شود؛ تعادل را با تست بار بسنج.
/// </para>
/// </summary>
public sealed class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    public string Hash(string plainPassword)
    {
        if (string.IsNullOrWhiteSpace(plainPassword))
            throw new ArgumentException("رمز عبور نمی‌تواند خالی باشد.", nameof(plainPassword));

        return BCrypt.Net.BCrypt.HashPassword(plainPassword, WorkFactor);
    }

    public bool Verify(string plainPassword, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(plainPassword) || string.IsNullOrWhiteSpace(passwordHash))
            return false;

        try
        {
            return BCrypt.Net.BCrypt.Verify(plainPassword, passwordHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            /* هش نامعتبر/خراب در دیتابیس نباید ۵۰۰ بدهد؛ یعنی «رمز درست نیست». */
            return false;
        }
    }

    /// <summary>اگر هش با Work Factor قدیمی ساخته شده باشد، در اولین ورود موفق ارتقا بده.</summary>
    public bool NeedsRehash(string passwordHash)
    {
        try
        {
            return BCrypt.Net.BCrypt.PasswordNeedsRehash(passwordHash, WorkFactor);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return true;
        }
    }
}
