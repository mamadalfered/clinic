using System.Net;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون لبه‌های گزارش روی دیتابیس خالی (fixture مستقل): صفرها، بازهٔ معکوس و
/// روند خالی. تضمین می‌کند `ResolveRange` و کوئری‌های تجمیدی روی دادهٔ تهی
/// نمی‌شکنند (مثلاً Sum روی مجموعهٔ خالی باید ۰ باشد نه خطا).
/// </summary>
public sealed class ReportEdgeApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public ReportEdgeApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Dashboard_on_empty_data_returns_zeros()
    {
        var response = await GetAsync("/api/reports/dashboard");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var data = ReadData(response);
        Assert.Equal(0, data.GetProperty("totalAppointments").GetInt32());
        Assert.Equal(0m, data.GetProperty("revenue").GetDecimal());
        Assert.Equal(0m, data.GetProperty("expenses").GetDecimal());
        Assert.Equal(0m, data.GetProperty("net").GetDecimal());
        Assert.Equal(0, data.GetProperty("patients").GetInt32());
        Assert.Equal(0, data.GetProperty("byStatus").GetArrayLength());
    }

    [Fact]
    public async Task Dashboard_survives_inverted_range()
    {
        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(5).ToString("yyyy-MM-ddTHH:mm:ssZ"));
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-5).ToString("yyyy-MM-ddTHH:mm:ssZ"));
        var response = await GetAsync($"/api/reports/dashboard?fromUtc={from}&toUtc={to}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Revenue_and_doctors_are_empty_arrays_when_no_data()
    {
        var revenue = await GetAsync("/api/reports/revenue");
        Assert.Equal(HttpStatusCode.OK, revenue.StatusCode);
        Assert.Equal(JsonValueKind.Array, ReadData(revenue).ValueKind);
        Assert.Equal(0, ReadData(revenue).GetArrayLength());

        var doctors = await GetAsync("/api/reports/doctors");
        Assert.Equal(HttpStatusCode.OK, doctors.StatusCode);
        Assert.Equal(0, ReadData(doctors).GetArrayLength());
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
