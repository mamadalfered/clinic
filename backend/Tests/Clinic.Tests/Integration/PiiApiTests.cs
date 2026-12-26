using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>یکپارچگی PII: شمارهٔ بیمار فقط برای نقش دارای care.pii آشکار است.</summary>
public sealed class PiiApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _admin = ApiTestFactory.TokenFor("admin");
    private readonly string _doctor = ApiTestFactory.TokenFor("doctor");

    public PiiApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Mobile_masked_for_doctor_visible_for_admin()
    {
        var mobile = "0912" + new Random().Next(1000000, 9999999);
        var create = await SendAsync(HttpMethod.Post, "/api/care/patients",
            JsonSerializer.Serialize(new { fullName = "پوشیده تست", mobile }), _admin);
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);

        var nameQuery = Uri.EscapeDataString("پوشیده تست");

        var asDoctor = await SendAsync(HttpMethod.Get, $"/api/care/patients?search={nameQuery}", null, _doctor);
        var doctorItem = ReadData(asDoctor).GetProperty("items").EnumerateArray()
            .First(e => e.GetProperty("fullName").GetString() == "پوشیده تست");
        Assert.Equal("•••", doctorItem.GetProperty("mobile").GetString());

        var asAdmin = await SendAsync(HttpMethod.Get, $"/api/care/patients?search={nameQuery}", null, _admin);
        var adminItem = ReadData(asAdmin).GetProperty("items").EnumerateArray()
            .First(e => e.GetProperty("fullName").GetString() == "پوشیده تست");
        Assert.Equal(mobile, adminItem.GetProperty("mobile").GetString());
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? json, string token)
    {
        using var request = new HttpRequestMessage(method, url);
        if (json is not null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    private static JsonElement ReadData(HttpResponseMessage response)
    {
        var body = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("data").Clone();
    }
}
