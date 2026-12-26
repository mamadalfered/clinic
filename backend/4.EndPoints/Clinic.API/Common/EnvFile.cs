using Microsoft.Extensions.Configuration;

namespace Clinic.API.Common;

/// <summary>
/// بارگذار فایل <c>.env</c> — تا کلیدهای حساس در appsettings.json و مخزن
/// git نباشند.
///
/// <para>
/// قواعد:
/// </para>
/// <list type="bullet">
/// <item>خطوط <c>KEY=VALUE</c>، خطوط کامنت (<c>#</c>) و پیشوند اختیاری
/// <c>export </c> پشتیبانی می‌شوند.</item>
/// <item>مقادیر می‌توانند داخل کوتیشن باشند.</item>
/// <item><c>__</c> به <c>:</c> تبدیل می‌شود (قرارداد .NET)، یعنی
/// <c>Jwt__Key</c> همان <c>Jwt:Key</c> است.</item>
/// <item>⚠️ متغیر محیطی واقعی <b>اولویت</b> دارد و با .env بازنویسی نمی‌شود
/// (در محیط تولید، تنظیمات orchestrator باید حاکم باشد).</item>
/// </list>
/// </summary>
public static class EnvFile
{
    public static string? LoadIfExists(IConfigurationBuilder configuration, string contentRootPath,
        string fileName = ".env")
    {
        var path = FindFile(contentRootPath, fileName);
        if (path is null) return null;

        var values = Parse(path);

        // فقط کلیدهایی که در محیط واقعی نیستند اضافه می‌شوند.
        var filtered = values
            .Where(pair => Environment.GetEnvironmentVariable(pair.Key) is null)
            .ToDictionary(pair => pair.Key.Replace("__", ":"), pair => (string?)pair.Value);

        if (filtered.Count > 0)
            configuration.AddInMemoryCollection(filtered);

        return path;
    }

    private static string? FindFile(string startDirectory, string fileName)
    {
        var directory = new DirectoryInfo(startDirectory);

        // تا دو سطح بالا می‌گردیم: backend/.env و ریشهٔ مخزن/.env
        for (var depth = 0; depth < 3 && directory is not null; depth++)
        {
            var candidate = Path.Combine(directory.FullName, fileName);
            if (File.Exists(candidate)) return candidate;
            directory = directory.Parent;
        }

        return null;
    }

    private static Dictionary<string, string> Parse(string path)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            if (line.StartsWith("export ", StringComparison.OrdinalIgnoreCase))
                line = line["export ".Length..].Trim();

            var separator = line.IndexOf('=');
            if (separator <= 0) continue;

            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            // حذف کوتیشن‌های اطراف
            if (value.Length >= 2
                && ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')))
            {
                value = value[1..^1];
            }

            if (key.Length > 0) values[key] = value;
        }

        return values;
    }
}
