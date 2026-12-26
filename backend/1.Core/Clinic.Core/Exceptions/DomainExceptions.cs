namespace Clinic.Core.Exceptions;

/*
  ============================================================================
  استثناهای دامنه — قرارداد ثابت «نوع استثنا → کد وضعیت HTTP»
  ============================================================================
  قاعده: لایه‌های Core و Application هیچ‌وقت HttpContext یا StatusCode
  نمی‌شناسند. آن‌ها فقط «معنای» خطا را با نوع استثنا بیان می‌کنند و
  GlobalExceptionMiddleware در لایهٔ API آن را به کد وضعیت نگاشت می‌کند.

  ⚠️ اگر نوع تازه‌ای اضافه کردی، **همان‌جا** در GlobalExceptionMiddleware
  هم نگاشتش را اضافه کن. استثنای نگاشت‌نشده به ۵۰۰ می‌رود و خطای کاربر
  به‌شکل «خرابی سرور» دیده می‌شود.
  ============================================================================
*/

/// <summary>موجودیت درخواستی یافت نشد → HTTP 404.</summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
    public NotFoundException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>خطای اعتبارسنجی با فهرست پیام‌ها → HTTP 400.</summary>
public class AppValidationException : Exception
{
    public List<string> Errors { get; }

    public AppValidationException(string message) : base(message) => Errors = new List<string>();

    public AppValidationException(string message, List<string> errors) : base(message) => Errors = errors;

    /// <summary>سازندهٔ راحتی برای آرایهٔ پیام‌ها (تا هر بار <c>new List</c> نوشته نشود).</summary>
    public AppValidationException(string message, params string[] errors)
        : base(message) => Errors = errors?.ToList() ?? new List<string>();
}

/// <summary>
/// نقض قاعدهٔ دامنه (گذار وضعیت نامجاز، عملیات روی موجودیت در وضعیت نادرست) → HTTP 400.
/// تفاوتش با <see cref="AppValidationException"/>: آن یکی «شکل ورودی» را رد می‌کند،
/// این یکی «وضعیت دامنه» را.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>
/// کاربر احراز هویت شده است ولی برای این عمل مجوز ندارد → HTTP 403.
/// ⚠️ عمداً از ۴۰۰ جدا است: ۴۰۰ یعنی «درخواستت غلط بود»، ۴۰۳ یعنی
/// «درخواستت درست بود ولی مجاز نیستی».
/// </summary>
public class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}

/// <summary>تضاد هم‌زمانی در ذخیره‌سازی → HTTP 409.</summary>
public class ConcurrencyException : Exception
{
    public ConcurrencyException(string message) : base(message) { }
    public ConcurrencyException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>زیرساخت در دسترس نیست (قطع دیتابیس، سرویس بیرونی) → HTTP 503.</summary>
public class ServiceUnavailableException : Exception
{
    public ServiceUnavailableException(string message) : base(message) { }
    public ServiceUnavailableException(string message, Exception inner) : base(message, inner) { }
}

/// <summary>
/// اعتبارنامهٔ نامعتبر (ایمیل/رمز غلط، توکن تکراری). عمداً پیام آن کلی است
/// تا مشخص نشود کدام‌یک از دو مقدار اشتباه بوده → HTTP 401.
/// </summary>
public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message) { }
}
