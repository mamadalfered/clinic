namespace Clinic.Core.Interfaces.Services;

public interface IPasswordHasher
{
    string Hash(string plainPassword);

    /// <summary>
    /// بررسی رمز — پیاده‌سازی باید در برابر حملهٔ زمان‌بندی مقاوم باشد
    /// (BCrypt ذاتاً هست). خروجی فقط true/false است.
    /// </summary>
    bool Verify(string plainPassword, string passwordHash);

    /// <summary>اگر الگوریتم هش قدیمی شده باشد، نیاز به ارتقا را گزارش می‌دهد.</summary>
    bool NeedsRehash(string passwordHash);
}
