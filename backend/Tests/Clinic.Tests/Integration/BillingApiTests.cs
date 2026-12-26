using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>آزمون یکپارچگی مالی: فاکتور از خدمت، پرداخت نقدی تا تسویه، و فهرست فاکتورها.</summary>
public sealed class BillingApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public BillingApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Invoice_then_payment_marks_paid()
    {
        var patient = await PostAsync("/api/care/patients",
            "{\"fullName\":\"بیمار مالی\",\"mobile\":\"09126000001\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString()!;

        var service = await PostAsync("/api/care/services",
            "{\"name\":\"ویزیت تخصصی\",\"specialty\":\"general\",\"durationMinutes\":30,\"price\":250000,\"depositAmount\":0}");
        var serviceId = ReadData(service).GetProperty("id").GetString();

        var invoice = await PostAsync($"/api/billing/patients/{patientId}/invoices",
            JsonSerializer.Serialize(new { serviceId, discount = 0 }));
        Assert.Equal(HttpStatusCode.OK, invoice.StatusCode);
        var invoiceData = ReadData(invoice);
        var invoiceId = invoiceData.GetProperty("id").GetString();
        Assert.Equal(250000, invoiceData.GetProperty("total").GetInt64());
        Assert.Equal("issued", invoiceData.GetProperty("status").GetString());

        var payment = await PostAsync($"/api/billing/patients/{patientId}/payments",
            JsonSerializer.Serialize(new { invoiceId, amount = 250000, method = "cash" }));
        Assert.Equal(HttpStatusCode.OK, payment.StatusCode);
        Assert.Equal("paid", ReadData(payment).GetProperty("status").GetString());

        var list = await GetAsync($"/api/billing/patients/{patientId}/invoices");
        var first = ReadData(list)[0];
        Assert.Equal("paid", first.GetProperty("status").GetString());
        Assert.Equal(0, first.GetProperty("remaining").GetInt64());
    }

    [Fact]
    public async Task Payment_over_remaining_is_rejected()
    {
        var patient = await PostAsync("/api/care/patients",
            "{\"fullName\":\"بیمار مالی دو\",\"mobile\":\"09126000002\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString()!;
        var service = await PostAsync("/api/care/services",
            "{\"name\":\"خدمت\",\"specialty\":\"general\",\"durationMinutes\":20,\"price\":100000,\"depositAmount\":0}");
        var serviceId = ReadData(service).GetProperty("id").GetString();
        var invoice = await PostAsync($"/api/billing/patients/{patientId}/invoices",
            JsonSerializer.Serialize(new { serviceId, discount = 0 }));
        var invoiceId = ReadData(invoice).GetProperty("id").GetString();

        var over = await PostAsync($"/api/billing/patients/{patientId}/payments",
            JsonSerializer.Serialize(new { invoiceId, amount = 999999, method = "cash" }));
        Assert.Equal(HttpStatusCode.BadRequest, over.StatusCode);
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
