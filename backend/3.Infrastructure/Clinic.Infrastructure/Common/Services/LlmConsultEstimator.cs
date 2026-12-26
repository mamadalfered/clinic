using System.Net.Http.Json;
using System.Text.Json;
using Clinic.Core.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.Common.Services;

/// <summary>
/// تخمین مدت ویزیت با مدل زبانی سازگار با API «OpenAI Chat Completions».
///
/// <para>
/// هم <b>Qwen</b> (DashScope حالت سازگار:
/// <c>https://dashscope.aliyuncs.com/compatible-mode/v1</c>، مدل مثلاً
/// <c>qwen-plus</c>) و هم <b>DeepSeek</b> (<c>https://api.deepseek.com/v1</c>،
/// مدل <c>deepseek-chat</c>) با همین کد کار می‌کنند؛ فقط BaseUrl/Model/ApiKey فرق دارد.
/// </para>
///
/// <para>
/// ⚠️ کانفیگ‌محور و fail-safe: اگر <c>Ai:Enabled</c> خاموش باشد یا کلید نباشد یا
/// صدا خطا/تایم‌اوت دهد، <c>null</c> برمی‌گرداند تا فراخوان از fallback غیر-AI
/// (میانگین متحرک) استفاده کند. هرگز درخواست کاربر را بلاک نمی‌کند.
/// </para>
/// </summary>
public sealed class LlmConsultEstimator : IConsultEstimator
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };

    private readonly ILogger<LlmConsultEstimator> _logger;
    private readonly bool _enabled;
    private readonly string _baseUrl;
    private readonly string _apiKey;
    private readonly string _model;
    private readonly int _minMinutes;
    private readonly int _maxMinutes;

    public LlmConsultEstimator(ILogger<LlmConsultEstimator> logger, IHostEnvironment environment,
        IConfiguration configuration)
    {
        _logger = logger;
        _enabled = configuration.GetValue("Ai:Enabled", false);
        _baseUrl = (configuration["Ai:BaseUrl"] ?? "https://api.deepseek.com/v1").TrimEnd('/');
        _apiKey = configuration["Ai:ApiKey"] ?? Environment.GetEnvironmentVariable("AI_API_KEY") ?? string.Empty;
        _model = configuration["Ai:Model"] ?? "deepseek-chat";
        _minMinutes = configuration.GetValue("Ai:MinConsultMinutes", 2);
        _maxMinutes = configuration.GetValue("Ai:MaxConsultMinutes", 30);

        if (_enabled && string.IsNullOrWhiteSpace(_apiKey))
            _logger.LogWarning("Ai:Enabled=true ولی Ai:ApiKey خالی است؛ تخمین AI غیرفعال می‌شود (fallback غیر-AI).");
    }

    public bool IsEnabled => _enabled && !string.IsNullOrWhiteSpace(_apiKey);

    public async Task<int?> EstimateMinutesAsync(string? complaint, string? ageGroup, bool isFollowUp,
        CancellationToken cancellationToken = default)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(complaint))
            return null;

        try
        {
            var system =
                "You are a clinic scheduling assistant. Given a patient's chief complaint, " +
                "return ONLY an integer: the expected GP consultation length in whole minutes. " +
                $"Allowed range {_minMinutes} to {_maxMinutes}. No explanation, no units, digits only.";

            var user = $"Complaint: {complaint}\nAge group: {ageGroup ?? "unspecified"}\n" +
                       $"Visit type: {(isFollowUp ? "follow-up (usually shorter)" : "first visit")}";

            var payload = new
            {
                model = _model,
                messages = new object[]
                {
                    new { role = "system", content = system },
                    new { role = "user", content = user },
                },
                temperature = 0.1,
                max_tokens = 8,
                stream = false,
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/chat/completions");
            request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {_apiKey}");
            request.Content = JsonContent.Create(payload);

            using var response = await Http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("LlmConsultEstimator: پاسخ {Status} از {Model}؛ از fallback استفاده می‌شود.",
                    (int)response.StatusCode, _model);
                return null;
            }

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var content = document.RootElement
                .GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();

            return ParseMinutes(content);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "LlmConsultEstimator: خطا در تخمین AI؛ fallback غیر-AI به‌کار می‌رود.");
            return null;
        }
    }

    /// <summary>استخراج اولین عدد صحیح از پاسخ و محدودکردن به بازهٔ مجاز.</summary>
    private int? ParseMinutes(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        var digits = new string(content.Where(char.IsDigit).ToArray());
        if (!int.TryParse(digits, out var minutes)) return null;
        if (minutes < _minMinutes || minutes > _maxMinutes) return null;
        return minutes;
    }
}
