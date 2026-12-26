using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون یکپارچگی موتور اسلات و رزرو آنلاین بیمار روی <see cref="ApiTestFactory"/>
/// (دیتابیس InMemory، JWT واقعی). seed کامل از طریق API انجام می‌شود تا داده و
/// خواندن در یک میزبان باشند. این تست‌ها رفتار کلیدی برش رزرو را قفل می‌کنند:
///  - دسترس‌پذیری عمومی بدون ورود کار می‌کند؛ اندپوینت پرسنل بدون توکن ۴۰۱ است؛
///  - اسلات آزاد از برنامهٔ حضور تولید می‌شود؛
///  - رزرو آنلاین با بیعانه → pendingPayment + hold + منبع online؛
///  - پس از رزرو، همان اسلات از فهرست آزاد حذف و رزرو دوباره رد می‌شود؛
///  - زمان خارج از برنامهٔ حضور رد می‌شود.
/// </summary>
public sealed class PublicBookingApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _staffToken = ApiTestFactory.TokenFor("admin");

    public PublicBookingApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    private static DateOnly TargetDate() => DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(7));
    private static int IranianWeekday(DateOnly date) => ((int)date.DayOfWeek + 1) % 7;

    private async Task<(string doctorId, string dateKey)> SeedDoctorWithScheduleAsync(int capacity = 1,
        bool published = true)
    {
        var doctor = await PostJsonAsync("/api/care/doctors",
            "{\"fullName\":\"دکتر تست\",\"specialty\":\"general\",\"visitFee\":100000}", _staffToken);
        doctor.EnsureSuccessStatusCode();
        var doctorId = ReadData(doctor).GetProperty("id").GetString()!;

        var date = TargetDate();
        var weekday = IranianWeekday(date);
        var scheduleJson = JsonSerializer.Serialize(new
        {
            slots = new[]
            {
                new
                {
                    dayOfWeek = weekday,
                    startTime = "08:00",
                    endTime = "11:00",
                    slotMinutes = 30,
                    capacityPerSlot = capacity,
                    isPublished = published,
                },
            },
        });
        var schedule = await PutJsonAsync($"/api/care/doctors/{doctorId}/schedule", scheduleJson, _staffToken);
        schedule.EnsureSuccessStatusCode();

        return (doctorId, date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    private async Task<string> CreateDepositServiceAsync()
    {
        var service = await PostJsonAsync("/api/care/services",
            "{\"name\":\"ویزیت\",\"specialty\":\"general\",\"durationMinutes\":30,\"price\":200000,\"depositAmount\":50000}",
            _staffToken);
        service.EnsureSuccessStatusCode();
        return ReadData(service).GetProperty("id").GetString()!;
    }

    [Fact]
    public async Task Public_availability_is_anonymous_and_lists_free_slots()
    {
        var (doctorId, dateKey) = await SeedDoctorWithScheduleAsync();

        var response = await _client.GetAsync($"/api/public/doctors/{doctorId}/availability?date={dateKey}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var slots = ReadData(response).GetProperty("slots");
        Assert.True(slots.GetArrayLength() > 0, $"بدنه: {await response.Content.ReadAsStringAsync()}");
        Assert.False(string.IsNullOrWhiteSpace(slots[0].GetProperty("startAtUtc").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(slots[0].GetProperty("localStart").GetString()));
    }

    [Fact]
    public async Task Staff_endpoints_require_authentication()
    {
        var anonymous = await _client.GetAsync("/api/care/doctors");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task Online_booking_with_deposit_creates_pending_appointment()
    {
        var (doctorId, dateKey) = await SeedDoctorWithScheduleAsync();
        var serviceId = await CreateDepositServiceAsync();
        var slot = await FirstFreeSlotAsync(doctorId, dateKey);

        var booking = await PostJsonAsync("/api/public/appointments", JsonSerializer.Serialize(new
        {
            doctorId,
            serviceId,
            startAtUtc = slot.GetProperty("startAtUtc").GetString(),
            patientFullName = "بیمار تست",
            patientMobile = "09121234567",
        }));

        Assert.Equal(HttpStatusCode.OK, booking.StatusCode);
        var data = ReadData(booking);
        Assert.True(data.GetProperty("requiresPayment").GetBoolean());
        Assert.Equal("pendingPayment", data.GetProperty("appointment").GetProperty("status").GetString());
        Assert.Equal("online", data.GetProperty("appointment").GetProperty("source").GetString());
    }

    [Fact]
    public async Task Booked_slot_is_removed_from_availability_and_rebooking_is_rejected()
    {
        var (doctorId, dateKey) = await SeedDoctorWithScheduleAsync();
        var serviceId = await CreateDepositServiceAsync();
        var slot = await FirstFreeSlotAsync(doctorId, dateKey);
        var startUtc = slot.GetProperty("startAtUtc").GetString()!;

        var first = await PostJsonAsync("/api/public/appointments", JsonSerializer.Serialize(new
        {
            doctorId, serviceId, startAtUtc = startUtc, patientFullName = "بیمار یک", patientMobile = "09121111111",
        }));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var after = await _client.GetAsync($"/api/public/doctors/{doctorId}/availability?date={dateKey}");
        var remaining = ReadData(after).GetProperty("slots").EnumerateArray()
            .Select(s => s.GetProperty("startAtUtc").GetString()).ToList();
        Assert.DoesNotContain(startUtc, remaining);

        var second = await PostJsonAsync("/api/public/appointments", JsonSerializer.Serialize(new
        {
            doctorId, serviceId, startAtUtc = startUtc, patientFullName = "بیمار دو", patientMobile = "09122222222",
        }));
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Booking_outside_schedule_is_rejected()
    {
        var (doctorId, _) = await SeedDoctorWithScheduleAsync();
        var bogus = TargetDate().ToDateTime(new TimeOnly(22, 0))
            .ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

        var response = await PostJsonAsync("/api/public/appointments", JsonSerializer.Serialize(new
        {
            doctorId, serviceId = (Guid?)null, startAtUtc = bogus,
            patientFullName = "بیمار تست", patientMobile = "09123333333",
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task My_appointments_shows_the_online_booking_for_that_mobile()
    {
        var (doctorId, dateKey) = await SeedDoctorWithScheduleAsync();
        var slot = await FirstFreeSlotAsync(doctorId, dateKey);
        const string mobile = "09127000123";

        // رزرو آنلاین بدون خدمت → بدون بیعانه → وضعیت booked.
        var booking = await PostJsonAsync("/api/public/appointments", JsonSerializer.Serialize(new
        {
            doctorId, serviceId = (Guid?)null, startAtUtc = slot.GetProperty("startAtUtc").GetString(),
            patientFullName = "بیمار پنل", patientMobile = mobile,
        }));
        Assert.Equal(HttpStatusCode.OK, booking.StatusCode);

        // بیمار با همان موبایل وارد می‌شود (توکن user با claim موبایل).
        var patientToken = ApiTestFactory.TokenFor("user", mobile: mobile);
        var me = await _client.SendAsync(ApiTestFactory.Request(HttpMethod.Get, "/api/me/appointments", patientToken));
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var mine = ReadData(me);
        Assert.True(mine.GetArrayLength() >= 1, $"نوبت بیمار دیده نشد: {await me.Content.ReadAsStringAsync()}");
    }

    [Fact]
    public async Task Unpublished_schedule_hidden_from_public_but_visible_to_staff()
    {
        var (doctorId, dateKey) = await SeedDoctorWithScheduleAsync(published: false);

        var publicResp = await _client.GetAsync($"/api/public/doctors/{doctorId}/availability?date={dateKey}");
        Assert.Equal(0, ReadData(publicResp).GetProperty("slots").GetArrayLength());

        var staffResp = await _client.SendAsync(
            ApiTestFactory.Request(HttpMethod.Get, $"/api/care/doctors/{doctorId}/slots?date={dateKey}", _staffToken));
        Assert.True(ReadData(staffResp).GetProperty("slots").GetArrayLength() > 0);
    }

    [Fact]
    public async Task Capacity_two_allows_two_bookings_on_the_same_slot()
    {
        var (doctorId, dateKey) = await SeedDoctorWithScheduleAsync(capacity: 2);
        var slot = await FirstFreeSlotAsync(doctorId, dateKey);
        var startUtc = slot.GetProperty("startAtUtc").GetString()!;

        var first = await PostJsonAsync("/api/public/appointments", JsonSerializer.Serialize(new
        {
            doctorId, serviceId = (Guid?)null, startAtUtc = startUtc,
            patientFullName = "بیمار یک", patientMobile = "09124000001",
        }));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await PostJsonAsync("/api/public/appointments", JsonSerializer.Serialize(new
        {
            doctorId, serviceId = (Guid?)null, startAtUtc = startUtc,
            patientFullName = "بیمار دو", patientMobile = "09124000002",
        }));
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    }

    [Fact]
    public async Task Leave_exception_removes_the_day_slots()
    {
        var (doctorId, dateKey) = await SeedDoctorWithScheduleAsync();

        var add = await PostJsonAsync($"/api/care/doctors/{doctorId}/exceptions",
            JsonSerializer.Serialize(new { date = dateKey, type = "leave", reason = "مرخصی" }), _staffToken);
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);

        var availability = await _client.GetAsync($"/api/public/doctors/{doctorId}/availability?date={dateKey}");
        Assert.Equal(0, ReadData(availability).GetProperty("slots").GetArrayLength());
    }

    private async Task<JsonElement> FirstFreeSlotAsync(string doctorId, string dateKey)
    {
        var response = await _client.GetAsync($"/api/public/doctors/{doctorId}/availability?date={dateKey}");
        var slots = ReadData(response).GetProperty("slots");
        Assert.True(slots.GetArrayLength() > 0, $"بدنه: {await response.Content.ReadAsStringAsync()}");
        return slots[0];
    }

    private Task<HttpResponseMessage> PostJsonAsync(string url, string json, string? token = null) =>
        SendAsync(HttpMethod.Post, url, json, token);

    private Task<HttpResponseMessage> PutJsonAsync(string url, string json, string? token = null) =>
        SendAsync(HttpMethod.Put, url, json, token);

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string json, string? token)
    {
        using var request = new HttpRequestMessage(method, url)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

        if (token is not null)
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
