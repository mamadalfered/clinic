using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Clinic.API.Common.Converters;

/// <summary>
/// تبدیل تاریخ شمسی/میلادی در مرز JSON.
///
/// نوشتن: تاریخ‌های <see cref="DateTime"/> به‌صورت شمسی `yyyy/MM/dd`
/// (و در صورت داشتن ساعت `yyyy/MM/dd HH:mm`) برگردانده می‌شوند.
/// خواندن: هم شمسی (`yyyy/MM/dd`) و هم ISO/میلادی پذیرفته می‌شود تا
/// درخواست‌های داخلی و قدیمی نشکنند.
///
/// تنظیم کلی: <c>DateDisplay:Calendar</c>؛ مقدار <c>Gregorian</c> تبدیل را
/// خاموش می‌کند.
/// </summary>
public sealed class JalaliDateTimeConverter : JsonConverter<DateTime>
{
    private readonly bool _useJalali;

    public JalaliDateTimeConverter(bool useJalali = true) => _useJalali = useJalali;

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert,
        JsonSerializerOptions options)
    {
        var raw = reader.TokenType == JsonTokenType.Null ? null : reader.GetString();
        if (string.IsNullOrWhiteSpace(raw)) return default;

        return JalaliDateHelper.ToGregorianOrIso(raw);
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        if (value == default)
        {
            writer.WriteStringValue(string.Empty);
            return;
        }

        writer.WriteStringValue(_useJalali
            ? JalaliDateHelper.ToJalali(value, value.TimeOfDay == TimeSpan.Zero
                ? "yyyy/MM/dd"
                : "yyyy/MM/dd HH:mm")
            : value.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture));
    }
}

public sealed class NullableJalaliDateTimeConverter : JsonConverter<DateTime?>
{
    private readonly JalaliDateTimeConverter _inner;

    public NullableJalaliDateTimeConverter(bool useJalali = true) => _inner = new(useJalali);

    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert,
        JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null) return null;
        var value = _inner.Read(ref reader, typeof(DateTime), options);
        return value == default ? null : value;
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value,
        JsonSerializerOptions options)
    {
        if (value is null || value == default)
        {
            writer.WriteNullValue();
            return;
        }

        _inner.Write(writer, value.Value, options);
    }
}

public static class JalaliDateHelper
{
    private static readonly PersianCalendar Calendar = new();

    public static string ToJalali(DateTime gregorian, string format = "yyyy/MM/dd")
    {
        if (gregorian == default) return string.Empty;

        int year = Calendar.GetYear(gregorian);
        int month = Calendar.GetMonth(gregorian);
        int day = Calendar.GetDayOfMonth(gregorian);

        if (format == "HH:mm")
            return $"{gregorian.Hour:00}:{gregorian.Minute:00}";
        if (format.Contains("HH:mm"))
            return $"{year:0000}/{month:00}/{day:00} {gregorian.Hour:00}:{gregorian.Minute:00}";
        return $"{year:0000}/{month:00}/{day:00}";
    }

    public static DateTime ToGregorianOrIso(string raw)
    {
        raw = ToEnglishDigits(raw.Trim());
        if (string.IsNullOrWhiteSpace(raw)) return default;

        // ISO/میلادی (شامل تاریخ‌های ارسالی قدیمی مرورگر)
        if (raw.Contains('-') || raw.Contains('T'))
        {
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var iso))
                return iso;
        }

        var parts = raw.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var dateParts = parts[0].Split('/');
        if (dateParts.Length != 3)
            throw new FormatException("قالب تاریخ باید yyyy/MM/dd باشد.");

        int year = int.Parse(dateParts[0], CultureInfo.InvariantCulture);
        int month = int.Parse(dateParts[1], CultureInfo.InvariantCulture);
        int day = int.Parse(dateParts[2], CultureInfo.InvariantCulture);

        int hour = 0, minute = 0, second = 0;
        if (parts.Length > 1)
        {
            var timeParts = parts[1].Split(':');
            hour = int.Parse(timeParts[0], CultureInfo.InvariantCulture);
            if (timeParts.Length > 1) minute = int.Parse(timeParts[1], CultureInfo.InvariantCulture);
            if (timeParts.Length > 2) second = int.Parse(timeParts[2], CultureInfo.InvariantCulture);
        }

        return Calendar.ToDateTime(year, month, day, hour, minute, second, 0);
    }

    public static string ToEnglishDigits(string input)
    {
        var chars = input.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (chars[i] is >= '۰' and <= '۹')
                chars[i] = (char)('0' + (chars[i] - '۰'));
            else if (chars[i] is >= '٠' and <= '٩')
                chars[i] = (char)('0' + (chars[i] - '٠'));
        }
        return new string(chars);
    }
}
