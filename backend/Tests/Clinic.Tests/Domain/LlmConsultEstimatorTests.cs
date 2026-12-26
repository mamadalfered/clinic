using Clinic.Infrastructure.Common.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace Clinic.Tests.Domain;

/// <summary>fail-safe بودن تخمین‌گر AI (بدون کلید ⇒ غیرفعال/null؛ صف را بلاک نمی‌کند).</summary>
public sealed class LlmConsultEstimatorTests
{
    private sealed class FakeEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = ".";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private static LlmConsultEstimator Build(Dictionary<string, string?> settings)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new LlmConsultEstimator(NullLogger<LlmConsultEstimator>.Instance, new FakeEnv(), config);
    }

    [Fact]
    public async Task Disabled_without_enabled_flag_returns_null()
    {
        var est = Build(new Dictionary<string, string?> { ["Ai:Enabled"] = "false", ["Ai:ApiKey"] = "x" });
        Assert.False(est.IsEnabled);
        Assert.Null(await est.EstimateMinutesAsync("درد سر", "adult", false));
    }

    [Fact]
    public async Task Enabled_but_no_api_key_is_not_active()
    {
        var est = Build(new Dictionary<string, string?> { ["Ai:Enabled"] = "true", ["Ai:ApiKey"] = "" });
        Assert.False(est.IsEnabled);
        Assert.Null(await est.EstimateMinutesAsync("درد سر", null, false));
    }

    [Fact]
    public async Task Empty_complaint_short_circuits()
    {
        var est = Build(new Dictionary<string, string?>
        {
            ["Ai:Enabled"] = "true", ["Ai:ApiKey"] = "k", ["Ai:BaseUrl"] = "http://127.0.0.1:1/v1",
        });
        Assert.True(est.IsEnabled);
        // بدون شکایت ⇒ بدون شبکه، null.
        Assert.Null(await est.EstimateMinutesAsync("   ", "adult", false));
    }

    [Fact]
    public async Task Unreachable_endpoint_fails_safe_to_null()
    {
        var est = Build(new Dictionary<string, string?>
        {
            ["Ai:Enabled"] = "true", ["Ai:ApiKey"] = "k", ["Ai:BaseUrl"] = "http://127.0.0.1:1/v1",
            ["Ai:Model"] = "test-model",
        });
        // پورت بسته ⇒ خطای شبکه ⇒ null (نه throw).
        Assert.Null(await est.EstimateMinutesAsync("درد شکم", "adult", false));
    }
}
