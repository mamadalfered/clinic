using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون یکپارچگی ردِ مجوز (۴۰۳): نقش `user` فقط `files.upload` دارد، پس باید از
/// همهٔ endpointهای `care.read`/`care.write` (پذیرش، مالی، پروندهٔ ساخت‌یافته،
/// تخصصی، گزارش) رد شود. تضمین می‌کند افزودن endpoint تازه بدون مجوز، بی‌صدا
/// باز نمی‌ماند.
/// </summary>
public sealed class PermissionDenialApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _userToken = ApiTestFactory.TokenFor("user");

    public PermissionDenialApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    [Theory]
    [InlineData("/api/care/patients")]                                  // care.read
    [InlineData("/api/reports/dashboard")]                              // care.read
    [InlineData("/api/care/patients/00000000-0000-0000-0000-000000000000/summary")] // care.read
    [InlineData("/api/care/patients/00000000-0000-0000-0000-000000000000/pregnancies")] // care.read
    public async Task Read_endpoints_deny_user(string url)
    {
        using var request = ApiTestFactory.Request(HttpMethod.Get, url, _userToken);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/care/patients", "{}")]                            // care.write
    [InlineData("/api/billing/expenses", "{}")]                        // care.write
    [InlineData("/api/care/patients/00000000-0000-0000-0000-000000000000/allergies", "{}")] // care.write
    [InlineData("/api/care/patients/00000000-0000-0000-0000-000000000000/ultrasound", "{}")] // care.write
    [InlineData("/api/care/encounters/00000000-0000-0000-0000-000000000000/dental", "{}")] // care.write
    public async Task Write_endpoints_deny_user(string url, string body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _userToken);
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Anonymous_is_unauthorized_not_forbidden()
    {
        using var request = ApiTestFactory.Request(HttpMethod.Get, "/api/care/patients");
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
