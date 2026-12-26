using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>آزمون یکپارچگی لیست انتظار: افزودن/فهرست/تغییر وضعیت/حذف.</summary>
public sealed class WaitlistApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public WaitlistApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Waitlist_requires_authentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/care/waitlist");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Add_list_update_remove_roundtrip()
    {
        var patient = await SendAsync(HttpMethod.Post, "/api/care/patients",
            "{\"fullName\":\"صف انتظار\",\"mobile\":\"09120009911\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString()!;
        var doctor = await SendAsync(HttpMethod.Post, "/api/care/doctors",
            "{\"fullName\":\"دکتر انتظار\",\"specialty\":\"general\",\"visitFee\":100000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;

        var preferred = DateTime.UtcNow.AddDays(4).ToString("yyyy-MM-ddTHH:mm:ssZ");
        var add = await SendAsync(HttpMethod.Post, "/api/care/waitlist", JsonSerializer.Serialize(new
        {
            patientId = Guid.Parse(patientId),
            doctorId = Guid.Parse(doctorId),
            preferredDateUtc = preferred,
            note = "تست",
        }));
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);
        var id = ReadData(add).GetProperty("id").GetString()!;
        Assert.Equal("صف انتظار", ReadData(add).GetProperty("patientName").GetString());

        // تکراری رد می‌شود.
        var dup = await SendAsync(HttpMethod.Post, "/api/care/waitlist", JsonSerializer.Serialize(new
        {
            patientId = Guid.Parse(patientId),
            doctorId = Guid.Parse(doctorId),
            preferredDateUtc = preferred,
        }));
        Assert.Equal(HttpStatusCode.BadRequest, dup.StatusCode);

        var list = await SendAsync(HttpMethod.Get, "/api/care/waitlist", null);
        Assert.Contains(ReadData(list).EnumerateArray(), e => e.GetProperty("id").GetString() == id);

        var setStatus = await SendAsync(HttpMethod.Put, $"/api/care/waitlist/{id}/status",
            "{\"status\":\"notified\"}");
        Assert.Equal(HttpStatusCode.OK, setStatus.StatusCode);
        Assert.Equal("notified", ReadData(setStatus).GetProperty("status").GetString());

        var remove = await SendAsync(HttpMethod.Delete, $"/api/care/waitlist/{id}", null);
        Assert.Equal(HttpStatusCode.OK, remove.StatusCode);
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
