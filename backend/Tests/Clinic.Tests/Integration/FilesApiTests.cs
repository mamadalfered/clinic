using System.Net;
using System.Text;
using System.Text.Json;

namespace Clinic.Tests.Integration;

/// <summary>
/// آزمون یکپارچگی فایل: آپلود نوع مجاز (public قابل‌دانلود)، رد نوع نامجاز (۴۰۰)،
/// الزام احراز هویت (۴۰۱) و محافظت فایل private از دسترسی ناشناس (۴۰۳).
/// </summary>
public sealed class FilesApiTests : IClassFixture<ApiTestFactory>
{
    private readonly HttpClient _client;
    private readonly string _uploadToken = ApiTestFactory.TokenFor("user"); // files.upload دارد

    public FilesApiTests(ApiTestFactory factory) => _client = factory.CreateClient();

    private static readonly byte[] PngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, // امضای PNG
        0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07,
    ];

    [Fact]
    public async Task Upload_public_image_is_downloadable_anonymously()
    {
        var id = await UploadAsync(PngBytes, "shot.png", "image/png", "public", _uploadToken);

        using var get = ApiTestFactory.Request(HttpMethod.Get, $"/api/files/{id}");
        var response = await _client.SendAsync(get);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 0);
    }

    [Fact]
    public async Task Upload_rejects_disallowed_content_type()
    {
        var response = await UploadRawAsync(PngBytes, "evil.exe", "application/x-msdownload", _uploadToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Upload_requires_authentication()
    {
        var response = await UploadRawAsync(PngBytes, "shot.png", "image/png", token: null);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Private_file_is_not_readable_anonymously()
    {
        var id = await UploadAsync(PngBytes, "doc.png", "image/png", "private", _uploadToken);

        using var get = ApiTestFactory.Request(HttpMethod.Get, $"/api/files/{id}");
        var response = await _client.SendAsync(get);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<string> UploadAsync(byte[] bytes, string name, string contentType,
        string visibility, string token)
    {
        var response = await UploadRawAsync(bytes, name, contentType, token, visibility);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.GetProperty("data").GetProperty("id").GetString()!;
    }

    private async Task<HttpResponseMessage> UploadRawAsync(byte[] bytes, string name,
        string contentType, string? token, string visibility = "public")
    {
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        form.Add(fileContent, "file", name);
        form.Add(new StringContent(visibility), "visibility");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/files") { Content = form };
        if (token is not null)
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        return await _client.SendAsync(request);
    }
}
