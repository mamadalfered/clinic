using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Clinic.Core.Interfaces.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Integration;

/// <summary>
/// رگرسیون SignalR: هر تغییر صف باید <see cref="IQueueNotifier.QueueChangedAsync"/> را برای
/// همان پزشک صدا بزند. اگر سیم‌کشی notifier از یکی از UseCaseهای صف حذف شود، این تست قرمز می‌شود.
/// </summary>
public sealed class QueueNotifierTests
{
    private sealed class RecordingQueueNotifier : IQueueNotifier
    {
        public List<(Guid DoctorId, string Reason)> Calls { get; } = new();
        public Task QueueChangedAsync(Guid doctorId, string reason, CancellationToken cancellationToken = default)
        {
            Calls.Add((doctorId, reason));
            return Task.CompletedTask;
        }
    }

    private sealed class NotifierFactory : ApiTestFactory
    {
        public RecordingQueueNotifier Recorder { get; } = new();

        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            // آخرین registration برنده است → notifier واقعی با نسخهٔ ضبط‌کننده جایگزین می‌شود.
            builder.ConfigureTestServices(services =>
            {
                var existing = services.FirstOrDefault(d => d.ServiceType == typeof(IQueueNotifier));
                if (existing is not null) services.Remove(existing);
                services.AddSingleton<IQueueNotifier>(Recorder);
            });
        }
    }

    private static async Task<Guid> CreateDoctorAsync(HttpClient http, string token)
    {
        var body = JsonSerializer.Serialize(new
        {
            fullName = "دکتر آزمون",
            specialty = "general",
            mobile = "09120009999",
            isOnline = true
        });
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/care/doctors")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var res = await http.SendAsync(req);
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task Enqueue_notifies_the_doctors_queue_group()
    {
        using var factory = new NotifierFactory();
        var http = factory.CreateClientFor();
        var admin = ApiTestFactory.TokenFor("admin");

        var doctorId = await CreateDoctorAsync(http, admin);

        var body = JsonSerializer.Serialize(new
        {
            patientFullName = "بیمار صف",
            patientMobile = "09121110000",
            source = "walkin",
            predictedMinutes = 10
        });
        var req = new HttpRequestMessage(HttpMethod.Post, $"/api/queue/{doctorId}/enqueue")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        var res = await http.SendAsync(req);
        res.EnsureSuccessStatusCode();

        Assert.Contains(factory.Recorder.Calls, c => c.DoctorId == doctorId && c.Reason == "enqueue");
    }

    [Fact]
    public async Task CallNext_notifies_after_calling_a_patient()
    {
        using var factory = new NotifierFactory();
        var http = factory.CreateClientFor();
        var admin = ApiTestFactory.TokenFor("admin");
        var doctorId = await CreateDoctorAsync(http, admin);

        // یک بیمار را صف و check-in کن تا قابل صدا زدن شود.
        var enqueue = new HttpRequestMessage(HttpMethod.Post, $"/api/queue/{doctorId}/enqueue")
        {
            Content = new StringContent(JsonSerializer.Serialize(new
            {
                patientFullName = "بیمار صداداشته",
                patientMobile = "09121110001",
                // آنلاین تا check-in یک انتقال واقعی باشد (حضوری از ابتدا «حاضر» است).
                source = "online"
            }), Encoding.UTF8, "application/json")
        };
        enqueue.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        var enqRes = await http.SendAsync(enqueue);
        enqRes.EnsureSuccessStatusCode();
        using var enqDoc = JsonDocument.Parse(await enqRes.Content.ReadAsStringAsync());
        var ticketId = enqDoc.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var checkin = new HttpRequestMessage(HttpMethod.Post, $"/api/queue/tickets/{ticketId}/checkin");
        checkin.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        (await http.SendAsync(checkin)).EnsureSuccessStatusCode();

        factory.Recorder.Calls.Clear();

        var call = new HttpRequestMessage(HttpMethod.Post, $"/api/queue/{doctorId}/call-next");
        call.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        var callRes = await http.SendAsync(call);
        var callBody = await callRes.Content.ReadAsStringAsync();
        Assert.True(callRes.IsSuccessStatusCode, "call-next failed: " + callBody);

        Assert.Contains(factory.Recorder.Calls, c => c.DoctorId == doctorId && c.Reason == "call-next");
    }

    [Fact]
    public async Task Booking_appointment_notifies_availability()
    {
        using var factory = new NotifierFactory();
        var http = factory.CreateClientFor();
        var admin = ApiTestFactory.TokenFor("admin");
        var doctorId = await CreateDoctorAsync(http, admin);

        // ثبت نوبت حضوری (نیازمند فقط پزشک فعال + زمان آینده) باید دسترس‌پذیری را خبر دهد.
        var body = JsonSerializer.Serialize(new
        {
            doctorId,
            patientFullName = "بیمار رزرو",
            patientMobile = "09121110002",
            source = "walkin",
            startAtUtc = "2027-01-01T10:00:00Z"
        });
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/care/appointments")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        var res = await http.SendAsync(req);
        res.EnsureSuccessStatusCode();

        Assert.Contains(factory.Recorder.Calls, c => c.DoctorId == doctorId && c.Reason == "appointment");
    }
}
