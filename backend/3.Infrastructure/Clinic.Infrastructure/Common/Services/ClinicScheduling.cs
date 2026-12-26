using Clinic.Core.Interfaces.Services;
using Microsoft.Extensions.Configuration;

namespace Clinic.Infrastructure.Common.Services;

/// <summary>
/// پیکربندی زمان‌بندی از بخش <c>Clinic:*</c>. منطقهٔ زمانی پیش‌فرض تهران است؛
/// اگر نام معتبر نباشد به UTC برمی‌گردد تا برنامه بالا بیاید و لاگ هشدار دهد.
/// </summary>
public sealed class ClinicScheduling : IClinicScheduling
{
    public ClinicScheduling(IConfiguration configuration)
    {
        var zone = configuration["Clinic:TimeZone"];
        if (string.IsNullOrWhiteSpace(zone))
            zone = "Asia/Tehran";

        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(zone);
            TimeZoneId = zone;
        }
        catch (TimeZoneNotFoundException)
        {
            TimeZoneId = "UTC";
        }

        var lead = configuration.GetValue("Clinic:MinLeadMinutes", 0);
        MinLeadMinutes = lead < 0 ? 0 : lead;
    }

    public string TimeZoneId { get; }
    public int MinLeadMinutes { get; }
}
