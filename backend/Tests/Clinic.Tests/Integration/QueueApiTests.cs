using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>آزمون یکپارچگی صف پذیرش: ورود، صدای بعدی، پایان، و رد صدای بدون بیمار حاضر.</summary>
public sealed class QueueApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _token = ApiTestFactory.TokenFor("admin");

    public QueueApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Enqueue_then_callnext_then_finish_flow()
    {
        var doctor = await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر صف\",\"specialty\":\"general\",\"visitFee\":100000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;

        var patient = await PostAsync("/api/care/patients",
            "{\"fullName\":\"بیمار صف\",\"mobile\":\"09129990001\"}");
        var patientId = ReadData(patient).GetProperty("id").GetString();

        var enqueue = await PostAsync($"/api/queue/{doctorId}/enqueue",
            JsonSerializer.Serialize(new { patientId, source = "walkIn" }));
        Assert.Equal(HttpStatusCode.OK, enqueue.StatusCode);
        var ticket = ReadData(enqueue);
        var ticketId = ticket.GetProperty("id").GetString();
        Assert.Equal(1, ticket.GetProperty("queueNumber").GetInt32());
        Assert.True(ticket.GetProperty("isArrived").GetBoolean());

        var state = await GetAsync($"/api/queue/{doctorId}");
        Assert.Equal(1, ReadData(state).GetProperty("waiting").GetArrayLength());

        var call = await PostAsync($"/api/queue/{doctorId}/call-next", "{}");
        Assert.Equal(HttpStatusCode.OK, call.StatusCode);
        Assert.Equal("called", ReadData(call).GetProperty("status").GetString());

        var finish = await PostAsync($"/api/queue/tickets/{ticketId}/finish",
            JsonSerializer.Serialize(new { actualMinutes = 10 }));
        Assert.Equal("done", ReadData(finish).GetProperty("status").GetString());
    }

    [Fact]
    public async Task CallNext_with_no_arrived_waiting_is_rejected()
    {
        var doctor = await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر خالی\",\"specialty\":\"general\",\"visitFee\":100000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;

        var call = await PostAsync($"/api/queue/{doctorId}/call-next", "{}");
        Assert.Equal(HttpStatusCode.BadRequest, call.StatusCode);
    }

    [Fact]
    public async Task Public_board_is_anonymous_and_exposes_no_personal_data()
    {
        var doctor = await PostAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر برد\",\"specialty\":\"general\",\"visitFee\":100000}");
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;

        await PostAsync($"/api/queue/{doctorId}/enqueue",
            "{\"patientFullName\":\"بیمار برد\",\"patientMobile\":\"09128887777\",\"source\":\"walkIn\"}");

        var response = await _client.GetAsync($"/api/public/queue/{doctorId}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        var data = JsonDocument.Parse(body).RootElement.GetProperty("data");
        Assert.Contains(1, data.GetProperty("waitingNumbers").EnumerateArray().Select(e => e.GetInt32()));
        // هیچ دادهٔ شخصی نباید در برد عمومی باشد.
        Assert.DoesNotContain("بیمار برد", body);
        Assert.DoesNotContain("09128887777", body);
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
