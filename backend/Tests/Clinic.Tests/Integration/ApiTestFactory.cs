using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Clinic.Infrastructure.Persistence;

namespace Clinic.Tests.Integration;

/// <summary>
/// پیکربندی مشترک تست‌های یکپارچه.
///
/// <para>
/// ⚠️ مقادیر از طریق متغیر محیطی تنظیم می‌شوند، نه
/// <c>ConfigureAppConfiguration</c>: Program.cs بخشی از پیکربندی (Rate Limit،
/// شبکهٔ پروکسی و CORS) را پیش از <c>builder.Build()</c> می‌خواند و منبع
/// اضافه‌شده در فکتوری دیرتر از آن اعمال می‌شود. متغیر محیطی از ابتدا در
/// دسترس است و <see cref="Clinic.API.Common.EnvFile"/> هم آن را بازنویسی
/// نمی‌کند.
/// </para>
/// </summary>
public static class TestConfig
{
    public const string JwtKey = "integration-tests-key-0123456789abcdef-0123456789";
    public const string Issuer = "ClinicAPI";
    public const string Audience = "ClinicApp";

    /// <summary>شبکهٔ پروکسی مورد اعتماد در تست‌های ForwardedHeaders.</summary>
    public const string TrustedNetwork = "172.16.0.0/12";

    /// <summary>سقف سیاست auth-strict در تست‌ها — عمداً کوچک تا 429 قابل آزمون باشد.</summary>
    public const int AuthPermitLimit = 3;

    private static readonly object Gate = new();
    private static bool _configured;

    public static void EnsureEnvironment()
    {
        lock (Gate)
        {
            if (_configured) return;

            Set("ASPNETCORE_ENVIRONMENT", "Testing");
            Set("DOTNET_ENVIRONMENT", "Testing");

            Set("Jwt__Key", JwtKey);
            Set("Jwt__Issuer", Issuer);
            Set("Jwt__Audience", Audience);

        Set("Https__Redirect", "false");
        Set("Database__MigrateOnStartup", "false");
        Set("Database__SeedOnStartup", "false");

        /* در تست (محیط Testing، نه Production) کد OTP در پاسخ برگردد تا
           جریان end-to-end ورود با OTP قابل آزمون باشد. در Production خاموش است. */
        Set("Otp__ExposeCodeInResponse", "true");

            /* ماتریس نقش×اندپوینت هزاران درخواست می‌فرستد؛ سقف عمومی و
               نوشتن/آپلود بالا می‌رود تا نتیجهٔ تست، وابسته به شمارندهٔ
               Rate Limit نباشد. auth-strict پایین می‌ماند و همان در
               تست‌های ForwardedHeaders استفاده می‌شود. */
            Set("RateLimiting__General__PermitLimit", "100000");
            Set("RateLimiting__AuthEndpoints__PermitLimit", AuthPermitLimit.ToString());
            Set("RateLimiting__WriteEndpoints__PermitLimit", "100000");
            Set("RateLimiting__UploadEndpoints__PermitLimit", "100000");

            Set("ForwardedHeaders__KnownNetworks__0", TrustedNetwork);

            var storage = Path.Combine(Path.GetTempPath(), "ifarm-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(storage);
            Set("Storage__RootPath", storage);

            _configured = true;
        }
    }

    private static void Set(string name, string value) =>
        Environment.SetEnvironmentVariable(name, value);
}

/// <summary>
/// هاست تست API با دیتابیس InMemory.
///
/// <para>
/// توکن‌ها امضای واقعی JWT دارند (نه هندلر احراز هویت جعلی)، پس همان
/// Pipeline تولید — Policy، Claim و پاسخ ۴۰۱/۴۰۳ — آزموده می‌شود.
/// </para>
/// </summary>
public class ApiTestFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = "tests-" + Guid.NewGuid().ToString("N");

    public ApiTestFactory() => TestConfig.EnsureEnvironment();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            /* آدرس IP در TestServer خالی است؛ این Middleware پیش از
               ForwardedHeaders آن را از هدر تست پر می‌کند. */
            services.AddSingleton<IStartupFilter, TestClientIpStartupFilter>();
        });
    }

    /// <summary>کلاینت با IP اتصال دلخواه (پیش‌فرض 127.0.0.1).</summary>
    public HttpClient CreateClientFor(string? remoteIp = null, string? forwardedFor = null)
    {
        var client = CreateClient();

        client.DefaultRequestHeaders.Remove("X-Test-Remote-IP");
        client.DefaultRequestHeaders.Add("X-Test-Remote-IP", remoteIp ?? "127.0.0.1");

        if (forwardedFor is not null)
            client.DefaultRequestHeaders.Add("X-Forwarded-For", forwardedFor);

        return client;
    }

    /// <summary>توکن واقعی برای یک نقش (با مجوزهای همان نقش از کاتالوگ).</summary>
    public static string TokenFor(string role, Guid? userId = null, string? mobile = null) =>
        TestTokens.Create(role, userId, mobile);

    public static HttpRequestMessage Request(HttpMethod method, string url, string? token = null,
        string? remoteIp = null, string? forwardedFor = null)
    {
        var request = new HttpRequestMessage(method, url);

        if (token is not null)
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        request.Headers.Add("X-Test-Remote-IP", remoteIp ?? "127.0.0.1");

        if (forwardedFor is not null)
            request.Headers.Add("X-Forwarded-For", forwardedFor);

        return request;
    }
}

/// <summary>جایگزینی <c>HttpContext.Connection.RemoteIpAddress</c> از هدر تست.</summary>
public sealed class TestClientIpStartupFilter : IStartupFilter
{
    public const string HeaderName = "X-Test-Remote-IP";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, nextMiddleware) =>
        {
            if (context.Request.Headers.TryGetValue(HeaderName, out var value)
                && IPAddress.TryParse(value.ToString(), out var address))
            {
                context.Connection.RemoteIpAddress = address;
            }

            await nextMiddleware();
        });

        next(app);
    };
}