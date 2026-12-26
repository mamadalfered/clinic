using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون یکپارچگی کاتالوگ تخصص: افزودن/فهرست عمومی، پذیرش تخصص تازه روی پزشک،
/// رد تخصص ناشناخته، و مسدودسازی حذف تخصصِ در حال استفاده.
/// </summary>
public sealed class ClinicSpecialtiesApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public ClinicSpecialtiesApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Public_specialties_is_anonymous_and_lists_created()
    {
        var created = await PostAsync("/api/care/specialties",
            "{\"key\":\"derma\",\"title\":\"پوست\",\"icon\":\"face\",\"sortOrder\":5}");
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        // بدون توکن — دسترسی عمومی.
        var publicResponse = await GetRawAsync("/api/public/specialties");
        Assert.Equal(HttpStatusCode.OK, publicResponse.StatusCode);

        var keys = ReadData(publicResponse).EnumerateArray()
            .Select(e => e.GetProperty("key").GetString()).ToList();
        Assert.Contains("derma", keys);
    }

    [Fact]
    public async Task Unknown_specialty_is_rejected_on_doctor_create()
    {
        var response = await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر ناشناخته\",\"specialty\":\"cardiologyx\",\"visitFee\":100000}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task New_specialty_allows_doctor_with_that_key()
    {
        var created = await PostAsync("/api/care/specialties",
            "{\"key\":\"cardio\",\"title\":\"قلب\",\"icon\":\"favorite\",\"sortOrder\":6}");
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);

        var doctor = await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر قلب\",\"specialty\":\"cardio\",\"visitFee\":150000}");
        Assert.Equal(HttpStatusCode.OK, doctor.StatusCode);
        Assert.Equal("cardio", ReadData(doctor).GetProperty("specialty").GetString());
    }

    [Fact]
    public async Task Delete_blocked_when_specialty_in_use()
    {
        var created = await PostAsync("/api/care/specialties",
            "{\"key\":\"ortho\",\"title\":\"ارتوپدی\",\"icon\":\"accessibility_new\",\"sortOrder\":7}");
        var specialtyId = ReadData(created).GetProperty("id").GetString()!;

        await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر ارتوپد\",\"specialty\":\"ortho\",\"visitFee\":120000}");

        var delete = await DeleteAsync($"/api/care/specialties/{specialtyId}");
        Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);
    }

    [Fact]
    public async Task Deactivated_specialty_hidden_from_public()
    {
        var created = await PostAsync("/api/care/specialties",
            "{\"key\":\"neuro\",\"title\":\"مغز\",\"icon\":\"psychology\",\"sortOrder\":8}");
        var data = ReadData(created);
        var id = data.GetProperty("id").GetString()!;

        var update = await PutAsync($"/api/care/specialties/{id}",
            "{\"title\":\"مغز و اعصاب\",\"icon\":\"psychology\",\"sortOrder\":8,\"isActive\":false}");
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var publicKeys = ReadData(await GetRawAsync("/api/public/specialties")).EnumerateArray()
            .Select(e => e.GetProperty("key").GetString()).ToList();
        Assert.DoesNotContain("neuro", publicKeys);

        var staffKeys = ReadData(await GetAsync("/api/care/specialties")).EnumerateArray()
            .Select(e => e.GetProperty("key").GetString()).ToList();
        Assert.Contains("neuro", staffKeys);
    }

    // ---------- helpers ----------
    private async Task<HttpResponseMessage> PostAsync(string url, string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        return await _client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> PutAsync(string url, string json)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        return await _client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> DeleteAsync(string url)
    {
        using var request = ApiTestFactory.Request(HttpMethod.Delete, url, _token);
        return await _client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> GetAsync(string url)
    {
        using var request = ApiTestFactory.Request(HttpMethod.Get, url, _token);
        return await _client.SendAsync(request);
    }

    private async Task<HttpResponseMessage> GetRawAsync(string url) => await _client.GetAsync(url);

    private static JsonElement ReadData(HttpResponseMessage response)
    {
        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("data").Clone();
    }
}
