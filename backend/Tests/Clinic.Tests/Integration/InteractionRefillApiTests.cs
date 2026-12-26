using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>آزمون یکپارچگی تداخل دارویی + تکرار نسخه روی API واقعی.</summary>
public sealed class InteractionRefillApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public InteractionRefillApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Check_endpoint_requires_authentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/care/drug-interactions/check")
        {
            Content = new StringContent("{\"drugNames\":[\"warfarin\"]}", Encoding.UTF8, "application/json"),
        };
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Adding_rule_makes_prescription_report_interaction()
    {
        // یک قانون تازه (تا مستقل از seed باشد).
        var a = "دارو" + Guid.NewGuid().ToString("N")[..6];
        var b = "دارو" + Guid.NewGuid().ToString("N").Substring(6, 6);
        var rule = await SendAsync(HttpMethod.Post, "/api/care/drug-interactions", JsonSerializer.Serialize(new
        {
            drugA = a, drugB = b, severity = "severe", description = "تست",
        }));
        Assert.Equal(HttpStatusCode.OK, rule.StatusCode);

        var check = await SendAsync(HttpMethod.Post, "/api/care/drug-interactions/check",
            JsonSerializer.Serialize(new { drugNames = new[] { a + " 500mg", b } }));
        Assert.Equal(HttpStatusCode.OK, check.StatusCode);
        Assert.True(ReadData(check).GetArrayLength() >= 1);
    }

    [Fact]
    public async Task Prescription_refill_flow()
    {
        var patient = await SendAsync(HttpMethod.Post, "/api/care/patients",
            "{\"fullName\":\"تکرار تست\",\"mobile\":\"09120007799\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString()!;
        var doctor = await SendAsync(HttpMethod.Post, "/api/care/doctors",
            "{\"fullName\":\"دکتر تکرار\",\"specialty\":\"general\",\"visitFee\":100000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;
        var encounter = await SendAsync(HttpMethod.Post, $"/api/care/patients/{patientId}/encounters",
            JsonSerializer.Serialize(new { doctorId = Guid.Parse(doctorId), chiefComplaint = "چکاپ" }));
        var encounterId = ReadData(encounter).GetProperty("id").GetString()!;

        var rx = await SendAsync(HttpMethod.Post, $"/api/care/encounters/{encounterId}/prescriptions",
            JsonSerializer.Serialize(new
            {
                items = new[] { new { drugName = "لبتروکسن", dose = "50", frequency = "صبحانه", durationDays = 30, refillsAllowed = 1 } },
            }));
        Assert.Equal(HttpStatusCode.OK, rx.StatusCode);
        var rxData = ReadData(rx);
        var prescriptionId = rxData.GetProperty("id").GetString()!;
        var itemId = rxData.GetProperty("items")[0].GetProperty("id").GetString()!;
        Assert.True(rxData.GetProperty("items")[0].GetProperty("canRefill").GetBoolean());

        var refill = await SendAsync(HttpMethod.Put,
            $"/api/care/prescriptions/{prescriptionId}/items/{itemId}/refill", null);
        Assert.Equal(HttpStatusCode.OK, refill.StatusCode);
        Assert.False(ReadData(refill).GetProperty("items")[0].GetProperty("canRefill").GetBoolean());

        // بار دوم → ۴۰۰ (ظرفیت تمام)
        var refill2 = await SendAsync(HttpMethod.Put,
            $"/api/care/prescriptions/{prescriptionId}/items/{itemId}/refill", null);
        Assert.Equal(HttpStatusCode.BadRequest, refill2.StatusCode);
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
