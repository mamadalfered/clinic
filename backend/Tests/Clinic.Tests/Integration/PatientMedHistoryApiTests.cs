using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>یکپارچگی: تماس اضطراری و تاریخچهٔ دارویی بیمار.</summary>
public sealed class PatientMedHistoryApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public PatientMedHistoryApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Emergency_contact_and_medication_history_flow()
    {
        var patient = await SendAsync(HttpMethod.Post, "/api/care/patients",
            "{\"fullName\":\"تاریخچه دارو\",\"mobile\":\"09120006655\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString()!;

        // تماس اضطراری
        var ec = await SendAsync(HttpMethod.Put, $"/api/care/patients/{patientId}/emergency-contact",
            "{\"emergencyContact\":\"همسر: 09120000099\"}");
        Assert.Equal(HttpStatusCode.OK, ec.StatusCode);
        Assert.Equal("همسر: 09120000099", ReadData(ec).GetProperty("emergencyContact").GetString());

        // ویزیت + نسخه
        var doctor = await SendAsync(HttpMethod.Post, "/api/care/doctors",
            "{\"fullName\":\"دکتر دارو\",\"specialty\":\"general\",\"visitFee\":100000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;
        var enc = await SendAsync(HttpMethod.Post, $"/api/care/patients/{patientId}/encounters",
            JsonSerializer.Serialize(new { doctorId = Guid.Parse(doctorId), chiefComplaint = "فشار" }));
        var encounterId = ReadData(enc).GetProperty("id").GetString()!;
        var rx = await SendAsync(HttpMethod.Post, $"/api/care/encounters/{encounterId}/prescriptions",
            JsonSerializer.Serialize(new { items = new[] { new { drugName = "آملودیپین", dose = "5", frequency = "روزی یک", durationDays = 30, refillsAllowed = 0 } } }));
        Assert.Equal(HttpStatusCode.OK, rx.StatusCode);

        // تاریخچهٔ دارویی بیمار شامل دارو است
        var meds = await SendAsync(HttpMethod.Get, $"/api/care/patients/{patientId}/medications", null);
        Assert.Equal(HttpStatusCode.OK, meds.StatusCode);
        Assert.Contains(ReadData(meds).EnumerateArray(), e => e.GetProperty("drugName").GetString() == "آملودیپین");
    }

    [Fact]
    public async Task Medications_requires_authentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/care/patients/00000000-0000-0000-0000-000000000000/medications");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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
