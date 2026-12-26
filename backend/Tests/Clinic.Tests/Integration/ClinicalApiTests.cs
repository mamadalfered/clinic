using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون یکپارچگی پروندهٔ بالینی: ثبت ویزیت برای بیمار، صدور نسخه، و خواندن
/// تاریخچه. رفتار کلیدی برش ۳ را قفل می‌کند.
/// </summary>
public sealed class ClinicalApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public ClinicalApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Encounter_and_prescription_flow_works()
    {
        var patient = await PostAsync("/api/care/patients",
            "{\"fullName\":\"مریم رضایی\",\"mobile\":\"09120001111\"}");
        Assert.Equal(HttpStatusCode.OK, patient.StatusCode);
        var patientId = ReadData(patient).GetProperty("id").GetString()!;

        var doctor = await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر آزمون\",\"specialty\":\"general\",\"visitFee\":100000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;

        var encounter = await PostAsync($"/api/care/patients/{patientId}/encounters", JsonSerializer.Serialize(new
        {
            doctorId,
            chiefComplaint = "درد گلو",
            temperatureC = 38.4,
            pulse = 92,
            diagnosis = "فارنژیت",
        }));
        Assert.Equal(HttpStatusCode.OK, encounter.StatusCode);
        var encounterId = ReadData(encounter).GetProperty("id").GetString()!;
        Assert.Equal("دکتر آزمون", ReadData(encounter).GetProperty("doctorName").GetString());

        var prescription = await PostAsync($"/api/care/encounters/{encounterId}/prescriptions",
            JsonSerializer.Serialize(new
            {
                notes = "بعد از غذا",
                items = new[]
                {
                    new { drugName = "آموکسی‌سیلین", dose = "500mg", frequency = "روزی سه بار", durationDays = 7 },
                },
            }));
        Assert.Equal(HttpStatusCode.OK, prescription.StatusCode);
        Assert.Equal("آموکسی‌سیلین", ReadData(prescription).GetProperty("items")[0].GetProperty("drugName").GetString());

        // تاریخچهٔ ویزیت بیمار شامل ویزیت ثبت‌شده است.
        var list = await GetAsync($"/api/care/patients/{patientId}/encounters");
        var items = ReadData(list);
        Assert.Equal(1, items.GetArrayLength());

        // نسخهٔ ویزیت شامل یک قلم است.
        var rxList = await GetAsync($"/api/care/encounters/{encounterId}/prescriptions");
        Assert.Equal(1, ReadData(rxList).GetArrayLength());
    }

    [Fact]
    public async Task Encounter_requires_authentication()
    {
        var response = await _client.PostAsync("/api/care/patients/00000000-0000-0000-0000-000000000000/encounters",
            new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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
