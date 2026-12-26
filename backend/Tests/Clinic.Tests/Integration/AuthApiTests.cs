using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون یکپارچگی ورود با OTP: درخواست کد → بررسی → ورود → تمدید → تشخیص
/// استفادهٔ مجدد → خروج. هر فراخوانِ محدودنرخ‌شده (auth-strict) با IP مجزا
/// فرستاده می‌شود تا سهمیهٔ هر IP (در تست = ۳) شکسته نشود.
/// </summary>
public sealed class AuthApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    // static: xUnit برای هر تست نمونهٔ تازه می‌سازد؛ شمارندهٔ نمونه‌ای باعث
    // تکرار IP و برخورد با سهمیهٔ rate limit می‌شد.
    private static int _ipCounter;

    public AuthApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    // 10.3.0.2, 10.3.0.3, ... — هر فراخوان یک IP تازه (بدون برخورد سهمیه).
    private static string NextIp() => $"10.3.0.{(++_ipCounter % 200) + 1}";

    [Fact]
    public async Task Otp_login_then_refresh_rotates_and_reuse_is_detected()
    {
        var mobile = "09120009101";

        var challenge = await PostJsonAsync("/api/auth/otp/request", new { mobile });
        Assert.Equal(HttpStatusCode.OK, challenge.StatusCode);
        var code = ReadData(challenge).GetProperty("devCode").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(code));

        var auth = await PostJsonAsync("/api/auth/otp/verify", new { mobile, code });
        Assert.Equal(HttpStatusCode.OK, auth.StatusCode);
        var authData = ReadData(auth);
        var accessToken = authData.GetProperty("accessToken").GetString()!;
        var refreshToken = authData.GetProperty("refreshToken").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(accessToken));

        // نشست با توکن access معتبر است.
        var me = await GetAsync("/api/auth/me", accessToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(mobile, ReadData(me).GetProperty("mobile").GetString());

        // تمدید → چرخش (توکن تازه و متفاوت).
        var refreshed = await PostJsonAsync("/api/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var newRefresh = ReadData(refreshed).GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(refreshToken, newRefresh);

        // استفادهٔ مجدد از توکن قدیمیِ باطل‌شده → ۴۰۱ و ابطال همهٔ نشست‌ها.
        var reuse = await PostJsonAsync("/api/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        // توکن تازه هم پس از تشخیص reuse باید باطل شده باشد.
        var afterReuse = await PostJsonAsync("/api/auth/refresh", new { refreshToken = newRefresh });
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Otp_verify_rejects_wrong_code()
    {
        var mobile = "09120009102";
        var challenge = await PostJsonAsync("/api/auth/otp/request", new { mobile });
        var code = ReadData(challenge).GetProperty("devCode").GetString()!;

        var wrong = code == "000000" ? "111111" : "000000";
        var response = await PostJsonAsync("/api/auth/otp/verify", new { mobile, code = wrong });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Otp_code_cannot_be_verified_twice()
    {
        var mobile = "09120009103";
        var challenge = await PostJsonAsync("/api/auth/otp/request", new { mobile });
        var code = ReadData(challenge).GetProperty("devCode").GetString()!;

        var first = await PostJsonAsync("/api/auth/otp/verify", new { mobile, code });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await PostJsonAsync("/api/auth/otp/verify", new { mobile, code });
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_refresh_token()
    {
        var mobile = "09120009104";
        var challenge = await PostJsonAsync("/api/auth/otp/request", new { mobile });
        var code = ReadData(challenge).GetProperty("devCode").GetString()!;
        var auth = await PostJsonAsync("/api/auth/otp/verify", new { mobile, code });
        var data = ReadData(auth);
        var accessToken = data.GetProperty("accessToken").GetString()!;
        var refreshToken = data.GetProperty("refreshToken").GetString()!;

        var logout = await PostJsonAsync("/api/auth/logout", new { allDevices = true }, accessToken);
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);

        var afterLogout = await PostJsonAsync("/api/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    private async Task<HttpResponseMessage> PostJsonAsync(string url, object body, string? token = null)
    {
        using var request = ApiTestFactory.Request(HttpMethod.Post, url, token, NextIp());
        request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        return await _client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> GetAsync(string url, string token)
    {
        using var request = ApiTestFactory.Request(HttpMethod.Get, url, token, NextIp());
        return await _client.SendAsync(request);
    }

    private static JsonElement ReadData(HttpResponseMessage response)
    {
        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("data").Clone();
    }
}
