using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون یکپارچگی پروندهٔ ساخت‌یافته: تنظیم گروه خونی، افزودن آلرژی/بیماری/سابقه،
/// و دیدن همه در خلاصهٔ بالینی. رفتار کلیدی برش #۲ را قفل می‌کند.
/// </summary>
public sealed class PatientRecordApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public PatientRecordApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Summary_shows_allergies_conditions_and_family()
    {
        var patient = await PostAsync("/api/care/patients",
            "{\"fullName\":\"سارا کاظمی\",\"mobile\":\"09120003333\"}");
        Assert.Equal(HttpStatusCode.OK, patient.StatusCode);
        var patientId = ReadData(patient).GetProperty("id").GetString()!;

        var blood = await PutAsync($"/api/care/patients/{patientId}/blood-type", "{\"bloodType\":\"O+\"}");
        Assert.Equal(HttpStatusCode.OK, blood.StatusCode);
        Assert.Equal("O+", ReadData(blood).GetProperty("bloodType").GetString());

        var allergy = await PostAsync($"/api/care/patients/{patientId}/allergies",
            "{\"substance\":\"پنی‌سیلین\",\"severity\":\"severe\"}");
        Assert.Equal(HttpStatusCode.OK, allergy.StatusCode);

        var condition = await PostAsync($"/api/care/patients/{patientId}/conditions",
            "{\"name\":\"آسم\",\"sinceDate\":\"2020-01-01T00:00:00Z\"}");
        Assert.Equal(HttpStatusCode.OK, condition.StatusCode);

        var family = await PostAsync($"/api/care/patients/{patientId}/family-history",
            "{\"relation\":\"پدر\",\"condition\":\"دیابت\"}");
        Assert.Equal(HttpStatusCode.OK, family.StatusCode);

        var summary = await GetAsync($"/api/care/patients/{patientId}/summary");
        Assert.Equal(HttpStatusCode.OK, summary.StatusCode);
        var data = ReadData(summary);
        Assert.Equal("O+", data.GetProperty("patient").GetProperty("bloodType").GetString());
        Assert.Equal(1, data.GetProperty("allergies").GetArrayLength());
        Assert.Equal("severe", data.GetProperty("allergies")[0].GetProperty("severity").GetString());
        Assert.Equal(1, data.GetProperty("conditions").GetArrayLength());
        Assert.Equal(1, data.GetProperty("familyHistories").GetArrayLength());
    }

    [Fact]
    public async Task Removing_allergy_drops_it_from_summary()
    {
        var patient = await PostAsync("/api/care/patients",
            "{\"fullName\":\"حسین test\",\"mobile\":\"09120004444\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString()!;

        var allergy = await PostAsync($"/api/care/patients/{patientId}/allergies",
            "{\"substance\":\"لاکتوز\"}");
        var allergyId = ReadData(allergy).GetProperty("id").GetString()!;

        var removed = await DeleteAsync($"/api/care/patients/allergies/{allergyId}");
        Assert.Equal(HttpStatusCode.OK, removed.StatusCode);

        var summary = await GetAsync($"/api/care/patients/{patientId}/summary");
        Assert.Equal(0, ReadData(summary).GetProperty("allergies").GetArrayLength());
    }

    [Fact]
    public async Task Attachment_requires_existing_media_file()
    {
        var patient = await PostAsync("/api/care/patients",
            "{\"fullName\":\"مدیا test\",\"mobile\":\"09120005555\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString()!;

        var response = await PostAsync($"/api/care/patients/{patientId}/attachments",
            $"{{\"mediaFileId\":\"{Guid.NewGuid()}\",\"kind\":\"lab\"}}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Summary_requires_authentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/care/patients/00000000-0000-0000-0000-000000000000/summary");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<HttpResponseMessage> PostAsync(string url, string json) => await SendAsync(HttpMethod.Post, url, json);
    private async Task<HttpResponseMessage> PutAsync(string url, string json) => await SendAsync(HttpMethod.Put, url, json);

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string json)
    {
        using var request = new HttpRequestMessage(method, url)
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

    private async Task<HttpResponseMessage> DeleteAsync(string url)
    {
        using var request = ApiTestFactory.Request(HttpMethod.Delete, url, _token);
        return await _client.SendAsync(request);
    }

    private static JsonElement ReadData(HttpResponseMessage response)
    {
        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("data").Clone();
    }
}
