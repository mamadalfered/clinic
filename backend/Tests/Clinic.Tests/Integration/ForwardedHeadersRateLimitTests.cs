using System.Net;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون زنجیرهٔ <c>UseForwardedHeaders → Rate Limiter</c>.
///
/// <para>
/// مسیر آزمون، <c>POST /api/auth/otp/request</c> است که سیاست
/// <c>auth-strict</c> با سقف <see cref="TestConfig.AuthPermitLimit"/> دارد.
/// بدنهٔ خالی باعث ۴۰۰ می‌شود ولی شمارندهٔ Rate Limit را مصرف می‌کند؛ پس
/// تفاوت ۴۰۰ و ۴۲۹ دقیقاً یعنی «پارتیشن عوض شد یا نه».
/// </para>
/// </summary>
public sealed class ForwardedHeadersRateLimitTests : IClassFixture<ApiTestFactory>
{
    private const string OtpRequestPath = "/api/auth/otp/request";
    private readonly ApiTestFactory _factory;

    public ForwardedHeadersRateLimitTests(ApiTestFactory factory) => _factory = factory;

    [Fact]
    public async Task Trusted_proxy_forwards_client_ip_for_rate_limit_partition()
    {
        // 172.16.5.5 داخل 172.16.0.0/12 است (پروکسی معتبر).
        const string proxy = "172.16.5.5";
        const string firstClient = "203.0.113.10";

        for (var i = 0; i < TestConfig.AuthPermitLimit; i++)
        {
            var response = await SendOtpAsync(proxy, firstClient);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        // همان IP کلاینت (از X-Forwarded-For) → پارتیشن پر شده است.
        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await SendOtpAsync(proxy, firstClient)).StatusCode);

        /* IP کلاینت دیگر از همان پروکسی → پارتیشن تازه. اگر ForwardedHeaders
           کار نکند هر دو درخواست با IP پروکسی یک پارتیشن می‌شدند و این‌جا هم
           ۴۲۹ می‌گرفتیم. */
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendOtpAsync(proxy, "203.0.113.11")).StatusCode);
    }

    [Fact]
    public async Task Untrusted_source_cannot_spoof_client_ip()
    {
        // 198.51.100.77 خارج از شبکهٔ معتبر است؛ X-Forwarded-For باید نادیده گرفته شود.
        const string untrusted = "198.51.100.77";

        for (var i = 0; i < TestConfig.AuthPermitLimit; i++)
        {
            var response = await SendOtpAsync(untrusted, "203.0.113.20");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var fourth = await SendOtpAsync(untrusted, "203.0.113.21");

        Assert.Equal(HttpStatusCode.TooManyRequests, fourth.StatusCode);
        Assert.True(fourth.Headers.Contains("Retry-After"));

        using var json = JsonDocument.Parse(await fourth.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.GetProperty("success").GetBoolean());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("correlationId").GetString()));
    }

    [Fact]
    public async Task Different_connection_ips_are_partitioned_separately()
    {
        for (var i = 0; i < TestConfig.AuthPermitLimit; i++)
        {
            var response = await SendOtpAsync("198.51.100.90", forwardedFor: null);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await SendOtpAsync("198.51.100.90", forwardedFor: null)).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendOtpAsync("198.51.100.91", forwardedFor: null)).StatusCode);
    }

    private Task<HttpResponseMessage> SendOtpAsync(string remoteIp, string? forwardedFor)
    {
        var request = ApiTestFactory.Request(HttpMethod.Post, OtpRequestPath,
            remoteIp: remoteIp, forwardedFor: forwardedFor);

        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        return _factory.CreateClient().SendAsync(request);
    }
}