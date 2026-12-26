using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>آزمون یکپارچگی ماژول‌های تخصصی (دندان/بارداری/سونو) روی API واقعی.</summary>
public sealed class SpecialtyApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public SpecialtyApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Dental_entry_attaches_to_encounter()
    {
        var (patientId, doctorId) = await SeedPatientAndDoctorAsync("09120008881", "دندان test");
        var encounterId = await CreateEncounterAsync(patientId, doctorId);

        var add = await PostAsync($"/api/care/encounters/{encounterId}/dental",
            "{\"toothNumber\":16,\"finding\":\"caries\",\"surface\":\"oc\"}");
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);

        var list = await GetAsync($"/api/care/encounters/{encounterId}/dental");
        var items = ReadData(list);
        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(16, items[0].GetProperty("toothNumber").GetInt32());
    }

    [Fact]
    public async Task Pregnancy_with_prenatal_visit_and_ultrasound_flow()
    {
        var (patientId, doctorId) = await SeedPatientAndDoctorAsync("09120008882", "باردار test");

        var preg = await PostAsync($"/api/care/patients/{patientId}/pregnancies",
            JsonSerializer.Serialize(new { doctorId = Guid.Parse(doctorId), lmpDate = DateTime.UtcNow.AddDays(-90) }));
        Assert.Equal(HttpStatusCode.OK, preg.StatusCode);
        var pregnancyId = ReadData(preg).GetProperty("id").GetString()!;

        var visit = await PostAsync($"/api/care/pregnancies/{pregnancyId}/visits",
            JsonSerializer.Serialize(new { visitDate = DateTime.UtcNow, gestationalWeek = 13, fetalHeartBpm = 150 }));
        Assert.Equal(HttpStatusCode.OK, visit.StatusCode);

        var list = await GetAsync($"/api/care/patients/{patientId}/pregnancies");
        var pregnancies = ReadData(list);
        Assert.Equal(1, pregnancies.GetArrayLength());
        Assert.Equal(1, pregnancies[0].GetProperty("visits").GetArrayLength());

        var us = await PostAsync($"/api/care/patients/{patientId}/ultrasound",
            "{\"region\":\"شکم\",\"findings\":\"طبیعی\"}");
        Assert.Equal(HttpStatusCode.OK, us.StatusCode);
        var usList = await GetAsync($"/api/care/patients/{patientId}/ultrasound");
        Assert.Equal(1, ReadData(usList).GetArrayLength());
    }

    [Fact]
    public async Task Specialty_requires_authentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/care/patients/00000000-0000-0000-0000-000000000000/pregnancies");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<(string PatientId, string DoctorId)> SeedPatientAndDoctorAsync(string mobile, string name)
    {
        var patient = await PostAsync("/api/care/patients", JsonSerializer.Serialize(new { fullName = name, mobile }));
        var patientId = ReadData(patient).GetProperty("id").GetString()!;
        var doctor = await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر تخصصی\",\"specialty\":\"general\",\"visitFee\":100000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;
        return (patientId, doctorId);
    }

    private async Task<string> CreateEncounterAsync(string patientId, string doctorId)
    {
        var enc = await PostAsync($"/api/care/patients/{patientId}/encounters",
            JsonSerializer.Serialize(new { doctorId = Guid.Parse(doctorId), chiefComplaint = "دندان‌درد" }));
        return ReadData(enc).GetProperty("id").GetString()!;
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
