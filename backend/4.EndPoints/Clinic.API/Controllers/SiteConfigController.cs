using Clinic.Application.Common.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Clinic.API.Controllers;

/// <summary>
/// پیکربندی عمومی سایت — <c>GET /api/site/config</c>.
/// <para>
/// فرانت زبان‌های فعال را پیش از رندر i18n می‌خواهد. این پروژه فارسی و
/// انگلیسی دارد و فارسی پیش‌فرض است.
/// </para>
/// </summary>
[ApiController]
[Route("api/site")]
[Produces("application/json")]
public sealed class SiteConfigController : ControllerBase
{
    [HttpGet("config")]
    [AllowAnonymous]
    public IActionResult Config() => Ok(ApiResponseHelper.Success(new
    {
        languages = new[] { "fa", "en" },
        countries = new[] { "IR" },
        defaultLanguage = "fa",
    }));

    /// <summary>کشور پیش‌فرض از IP — این پروژه یک کشور دارد.</summary>
    [HttpGet("/api/geo-country")]
    [AllowAnonymous]
    public IActionResult GeoCountry() => Ok(ApiResponseHelper.Success(new { country = "IR" }));
}
