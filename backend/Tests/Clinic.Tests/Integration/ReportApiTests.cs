using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون یکپارچگی گزارش/داشبورد: الزام احراز هویت و بازتاب نوبت ثبت‌شده در
/// شمارش‌ها. رفتار کلیدی برش #۴ را قفل می‌کند.
/// </summary>
public sealed class ReportApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public ReportApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Dashboard_requires_authentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/reports/dashboard");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Dashboard_counts_a_booked_appointment_in_range()
    {
        var patient = await PostAsync("/api/care/patients",
            "{\"fullName\":\"گزارش test\",\"mobile\":\"09120007777\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString()!;

        var doctor = await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر گزارش\",\"specialty\":\"general\",\"visitFee\":120000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;

        var start = DateTime.UtcNow.AddDays(3);
        var book = await PostAsync("/api/care/appointments", JsonSerializer.Serialize(new
        {
            doctorId = Guid.Parse(doctorId),
            patientId = Guid.Parse(patientId),
            startAtUtc = start,
            source = "walkIn",
        }));
        Assert.Equal(HttpStatusCode.OK, book.StatusCode);

        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-ddTHH:mm:ssZ"));
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddDays(10).ToString("yyyy-MM-ddTHH:mm:ssZ"));
        var dash = await GetAsync($"/api/reports/dashboard?fromUtc={from}&toUtc={to}");
        Assert.Equal(HttpStatusCode.OK, dash.StatusCode);
        var data = ReadData(dash);
        Assert.True(data.GetProperty("totalAppointments").GetInt32() >= 1);
        Assert.True(data.GetProperty("byStatus").GetArrayLength() >= 1);

        // پزشک در گزارش عملکرد ظاهر می‌شود.
        var perf = await GetAsync($"/api/reports/doctors?fromUtc={from}&toUtc={to}");
        Assert.Equal(HttpStatusCode.OK, perf.StatusCode);
        Assert.Contains(ReadData(perf).EnumerateArray(),
            el => el.GetProperty("doctorName").GetString() == "دکتر گزارش");
    }

    [Fact]
    public async Task Revenue_trend_returns_array()
    {
        var response = await GetAsync("/api/reports/revenue");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(JsonValueKind.Array, ReadData(response).ValueKind);
    }

    [Fact]
    public async Task Appointments_trend_requires_authentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/reports/appointments");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Appointments_trend_returns_array_with_day_fields()
    {
        // یک نوبت در بازه می‌سازیم تا نقطهٔ روند تضمین‌شده وجود داشته باشد.
        var patient = await PostAsync("/api/care/patients",
            "{\"fullName\":\"روند test\",\"mobile\":\"09120007788\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString()!;
        var doctor = await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر روند\",\"specialty\":\"general\",\"visitFee\":100000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;
        await PostAsync("/api/care/appointments", JsonSerializer.Serialize(new
        {
            doctorId = Guid.Parse(doctorId),
            patientId = Guid.Parse(patientId),
            startAtUtc = DateTime.UtcNow.AddDays(1),
            source = "walkIn",
        }));

        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-14).ToString("yyyy-MM-ddTHH:mm:ssZ"));
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddDays(5).ToString("yyyy-MM-ddTHH:mm:ssZ"));
        var response = await GetAsync($"/api/reports/appointments?fromUtc={from}&toUtc={to}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = ReadData(response);
        Assert.Equal(JsonValueKind.Array, data.ValueKind);
        Assert.True(data.GetArrayLength() >= 1);
        foreach (var point in data.EnumerateArray())
        {
            Assert.True(point.TryGetProperty("day", out _));
            Assert.True(point.GetProperty("total").GetInt32() >= 1);
        }
    }

    private async Task<HttpResponseMessage> PostAsync(string url, string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        return await _client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> GetAsync(string url)
    {
        using var request = ApiTestFactory.Request(HttpMethod.Get, url, _token);
        return await _client.SendAsync(request);
    }

    private static JsonElement ReadData(HttpResponseMessage response)
    {
        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("data").Clone();
    }
}
