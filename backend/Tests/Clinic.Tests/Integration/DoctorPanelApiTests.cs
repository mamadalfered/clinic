using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// رگرسیون لینک User↔Doctor و پنل پزشک: لینک خودکار با موبایل تأییدشده،
/// پاسخ ۴۰۴ برای موبایل بی‌ربط، و خواندن صفِ همان پزشک.
/// </summary>
public sealed class DoctorPanelApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _admin = ApiTestFactory.TokenFor("admin");

    public DoctorPanelApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    private static HttpRequestMessage Build(HttpMethod method, string url, string? token, string? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        return request;
    }

    private static async Task<JsonElement> DataAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(json).RootElement.GetProperty("data");
    }

    private async Task<string> CreateDoctorAsync(string mobile)
    {
        var resp = await _client.SendAsync(Build(HttpMethod.Post, "/api/care/doctors", _admin,
            JsonSerializer.Serialize(new { fullName = "دکتر تست", specialty = "general", mobile, visitFee = 100000 })));
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        return (await DataAsync(resp)).GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task Get_my_doctor_auto_links_by_verified_mobile()
    {
        var mobile = "09990001111";
        var doctorId = await CreateDoctorAsync(mobile);
        var doctorUserId = Guid.NewGuid();
        var token = ApiTestFactory.TokenFor("doctor", doctorUserId, mobile);

        var resp = await _client.SendAsync(Build(HttpMethod.Get, "/api/me/doctor", token));
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var data = await DataAsync(resp);
        Assert.Equal(doctorId, data.GetProperty("id").GetString());
        Assert.Equal(doctorUserId.ToString(), data.GetProperty("userId").GetString());
    }

    [Fact]
    public async Task Link_my_doctor_returns_404_when_no_match()
    {
        var token = ApiTestFactory.TokenFor("doctor", Guid.NewGuid(), "09990009999");
        var resp = await _client.SendAsync(Build(HttpMethod.Post, "/api/me/doctor/link", token, "{}"));
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Get_my_doctor_returns_404_when_no_match()
    {
        var token = ApiTestFactory.TokenFor("doctor", Guid.NewGuid(), "09990008888");
        var resp = await _client.SendAsync(Build(HttpMethod.Get, "/api/me/doctor", token));
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Doctor_can_read_own_queue_state()
    {
        var mobile = "09990002222";
        var doctorId = await CreateDoctorAsync(mobile);
        var token = ApiTestFactory.TokenFor("doctor", Guid.NewGuid(), mobile);

        var enq = await _client.SendAsync(Build(HttpMethod.Post, $"/api/queue/{doctorId}/enqueue", token,
            JsonSerializer.Serialize(new { patientFullName = "بیمار صف", patientMobile = "09990003333", complaint = "سردرد" })));
        Assert.Equal(HttpStatusCode.OK, enq.StatusCode);

        var state = await _client.SendAsync(Build(HttpMethod.Get, $"/api/queue/{doctorId}", token));
        Assert.Equal(HttpStatusCode.OK, state.StatusCode);
        var waiting = (await DataAsync(state)).GetProperty("waiting");
        Assert.True(waiting.GetArrayLength() >= 1);
        // قرارداد DTO: هر تیکت در انتظار شماره و وضعیت دارد.
        Assert.True(waiting[0].TryGetProperty("queueNumber", out _));
        Assert.Equal("waiting", waiting[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Me_doctor_requires_authentication()
    {
        var resp = await _client.GetAsync("/api/me/doctor");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }
}
