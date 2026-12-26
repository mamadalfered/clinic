namespace Clinic.API.Common;

/// <summary>
/// گارد پیکربندی تولید — «fail fast» به‌جای اجرای ناامن.
///
/// <para>
/// ⚠️ فلسفه: یک تنظیم ناامن (کلید کوتاه، CORS باز، seed روشن) در تولید
/// نباید فقط «لاگ هشدار» بدهد؛ باید برنامه را بالا نیاورد. سرویسی که بالا
/// نمی‌آید قابل تشخیص است؛ سرویسی که با تنظیم ناامن بالا می‌آید، ماه‌ها
/// بی‌صدا آسیب می‌زند.
/// </para>
/// </summary>
public static class ProductionConfigurationValidator
{
    public static void Validate(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!environment.IsProduction()) return;

        var problems = new List<string>();

        var jwtKey = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey))
        {
            problems.Add("Jwt:Key تنظیم نشده است.");
        }
        else if (jwtKey.Length < 32)
        {
            problems.Add($"Jwt:Key باید حداقل ۳۲ کاراکتر باشد (طول فعلی: {jwtKey.Length}).");
        }

        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

        if (origins.Length == 0)
            problems.Add("Cors:AllowedOrigins خالی است؛ در تولید باید فهرست دامنه‌های مجاز صریح باشد.");

        if (origins.Any(origin => origin.Trim() == "*"))
            problems.Add("Cors:AllowedOrigins نباید «*» باشد (خصوصاً همراه با Credentials).");

        if (configuration.GetValue("Database:SeedOnStartup", false))
            problems.Add("Database:SeedOnStartup در تولید باید false باشد.");

        if (configuration.GetValue("Database:MigrateOnStartup", false))
        {
            /* مهاجرت خودکار در تولید ممنوع نیست، ولی باید آگاهانه باشد؛
               این‌جا فقط هشدار می‌دهیم که در مستند ثبت شود. */
        }

        if (configuration.GetValue("Swagger:Enabled", false))
            problems.Add("Swagger:Enabled در تولید باید false باشد (نقشهٔ کامل API را لو می‌دهد).");

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "پیکربندی محیط تولید ناامن است و برنامه بالا نیامد:\n- "
                + string.Join("\n- ", problems));
        }
    }
}
