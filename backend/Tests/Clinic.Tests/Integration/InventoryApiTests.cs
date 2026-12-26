using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>آزمون یکپارچگی موجودی: ساخت/فهرست/کسر موجودی/رد کسر بیش از حد.</summary>
public sealed class InventoryApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public InventoryApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Inventory_requires_authentication()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/care/inventory");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_adjust_and_reject_overdraw()
    {
        var name = "قرص-تست-" + Guid.NewGuid().ToString("N")[..8];
        var create = await SendAsync(HttpMethod.Post, "/api/care/inventory", JsonSerializer.Serialize(new
        {
            name,
            category = "medicine",
            unit = "قرص",
            quantity = 10m,
            reorderLevel = 3m,
        }));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        var data = ReadData(create);
        var id = data.GetProperty("id").GetString()!;
        Assert.False(data.GetProperty("isLow").GetBoolean());

        // کسر ۸ → موجودی ۲ → isLow true
        var out8 = await SendAsync(HttpMethod.Put, $"/api/care/inventory/{id}/stock",
            "{\"direction\":\"out\",\"amount\":8}");
        Assert.Equal(HttpStatusCode.OK, out8.StatusCode);
        Assert.True(ReadData(out8).GetProperty("isLow").GetBoolean());

        // کسر بیش از موجودی → ۴۰۰
        var bad = await SendAsync(HttpMethod.Put, $"/api/care/inventory/{id}/stock",
            "{\"direction\":\"out\",\"amount\":100}");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var list = await SendAsync(HttpMethod.Get, "/api/care/inventory?onlyLow=true", null);
        Assert.Contains(ReadData(list).EnumerateArray(), e => e.GetProperty("id").GetString() == id);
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
