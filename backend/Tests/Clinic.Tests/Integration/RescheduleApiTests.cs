using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>یکپارچگی تغییر زمان نوبت: موفق + رد تداخل.</summary>
public sealed class RescheduleApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public RescheduleApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    private static readonly Random Rng = new();
    private static string UniqueMobile() => "0912" + Rng.Next(1000000, 9999999);

    private async Task<(string patientId, string doctorId)> SeedPatientDoctor(string tag)
    {
        var p = await SendAsync(HttpMethod.Post, "/api/care/patients",
            JsonSerializer.Serialize(new { fullName = "بیمار " + tag, mobile = UniqueMobile() }));
        var d = await SendAsync(HttpMethod.Post, "/api/care/doctors",
            "{\"fullName\":\"دکتر resched\",\"specialty\":\"general\",\"visitFee\":100000}");
        return (ReadData(p).GetProperty("id").GetString()!, ReadData(d).GetProperty("id").GetString()!);
    }

    [Fact]
    public async Task Reschedule_moves_appointment_and_rejects_conflict()
    {
        var (patientId, doctorId) = await SeedPatientDoctor("A");

        var t1 = DateTime.UtcNow.AddDays(3).ToString("yyyy-MM-ddTHH:mm:ssZ");
        var t2 = DateTime.UtcNow.AddDays(4).ToString("yyyy-MM-ddTHH:mm:ssZ");

        var appt = await SendAsync(HttpMethod.Post, "/api/care/appointments", JsonSerializer.Serialize(new
        {
            doctorId = Guid.Parse(doctorId), patientId = Guid.Parse(patientId), startAtUtc = t1, source = "walkIn",
        }));
        Assert.Equal(HttpStatusCode.OK, appt.StatusCode);
        var apptId = ReadData(appt).GetProperty("appointment").GetProperty("id").GetString()!;

        // تغییر زمان موفق
        var res = await SendAsync(HttpMethod.Put, $"/api/care/appointments/{apptId}/reschedule",
            JsonSerializer.Serialize(new { startAtUtc = t2 }));
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        // نوبت دوم روی t2 بساز تا تداخل ایجاد شود
        var (p2, _) = (await SeedPatientDoctor("B"));
        var appt2 = await SendAsync(HttpMethod.Post, "/api/care/appointments", JsonSerializer.Serialize(new
        {
            doctorId = Guid.Parse(doctorId), patientId = p2, startAtUtc = DateTime.UtcNow.AddDays(6).ToString("yyyy-MM-ddTHH:mm:ssZ"), source = "walkIn",
        }));
        var appt2Id = ReadData(appt2).GetProperty("appointment").GetProperty("id").GetString()!;

        // appt2 را روی t2 (رزرو appt) ببر → ۴۰۰
        var clash = await SendAsync(HttpMethod.Put, $"/api/care/appointments/{appt2Id}/reschedule",
            JsonSerializer.Serialize(new { startAtUtc = t2 }));
        Assert.Equal(HttpStatusCode.BadRequest, clash.StatusCode);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? json)
    {
        using var request = new HttpRequestMessage(method, url);
        if (json is not null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        return await _client.SendAsync(request);
    }

    private static JsonElement ReadData(HttpResponseMessage response)
    {
        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("data").Clone();
    }
}
