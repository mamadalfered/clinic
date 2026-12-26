using System.Net.Http;
using System.Text;
using System.Text.Json;
using Clinic.Core.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.Common.Services;

/// <summary>
/// ارسال پیامک با <b>ملی‌پیامک</b> (Melipayamak) از طریق REST.
///
/// <para>
/// با بخش پیکربندی <c>Sms:Melipayamak</c> فعال می‌شود:
/// <c>Enabled</c>, <c>Username</c>, <c>Password</c>, <c>LineNumber</c>,
/// <c>BaseUrl</c> (پیش‌فرض https://api.melipayamak.com). اگر فعال نباشد یا
/// اعتبارنامه نباشد، فقط لاگ می‌کند تا جریان توسعه نمی‌شکند.
/// </para>
/// </summary>
public sealed class MelipayamakSmsSender : ISmsSender
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly ILogger<MelipayamakSmsSender> _logger;
    private readonly IHostEnvironment _environment;
    private readonly bool _enabled;
    private readonly string _baseUrl;
    private readonly string _username;
    private readonly string _password;
    private readonly string _lineNumber;

    public MelipayamakSmsSender(ILogger<MelipayamakSmsSender> logger, IHostEnvironment environment,
        IConfiguration configuration)
    {
        _logger = logger;
        _environment = environment;

        _enabled = configuration.GetValue("Sms:Melipayamak:Enabled", false);
        _username = configuration["Sms:Melipayamak:Username"] ?? string.Empty;
        _password = configuration["Sms:Melipayamak:Password"] ?? string.Empty;
        _lineNumber = configuration["Sms:Melipayamak:LineNumber"] ?? string.Empty;
        _baseUrl = (configuration["Sms:Melipayamak:BaseUrl"] ?? "https://api.melipayamak.com").TrimEnd('/');
    }

    public Task SendOtpAsync(string mobile, string code, CancellationToken cancellationToken = default) =>
        _ = SendAsync(mobile, $"کد ورود: {code}", cancellationToken);

    public async Task<string?> SendAsync(string mobile, string body, CancellationToken cancellationToken = default)
    {
        if (!_enabled || string.IsNullOrWhiteSpace(_username) || string.IsNullOrWhiteSpace(_password))
        {
            if (_environment.IsDevelopment())
                _logger.LogInformation("ملی‌پیامک (غیرفعال): پیامک به {Mobile}: {Body}", mobile, body);
            else
                _logger.LogWarning("ملی‌پیامک پیکربندی نشده؛ پیامک به {Mobile} ارسال نشد.", mobile);
            return null;
        }

        try
        {
            var url = $"{_baseUrl}/api/send/username/{Uri.EscapeDataString(_username)}/{Uri.EscapeDataString(_password)}";
            var payload = new { to = new[] { mobile }, text = body, @from = _lineNumber };
            using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await Http.PostAsync(url, content, cancellationToken);
            response.EnsureSuccessStatusCode();
            var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

            var billingId = json.RootElement.TryGetProperty("RetStatus", out _) 
                && json.RootElement.TryGetProperty("BillingID", out var id) ? id.ToString() : null;

            _logger.LogInformation("پیامک به {Mobile} با ملی‌پیامک ارسال شد. BillingId={BillingId}", mobile, billingId);
            return billingId;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "ارسال پیامک ملی‌پیامک به {Mobile} ناموفق بود.", mobile);
            return null;
        }
    }
}
