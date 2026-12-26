namespace Clinic.Core.Common;

/// <summary>
/// کلاس پایهٔ همهٔ موجودیت‌های دامنه.
///
/// <para>
/// قاعده: هر موجودیتی که در دیتابیس ذخیره می‌شود از این کلاس ارث می‌برد تا
/// «زمان ایجاد/ویرایش» یک قرارداد یکسان داشته باشد. زمان‌ها همیشه UTC هستند؛
/// تبدیل به وقت محلی فقط در لایهٔ نمایش انجام می‌شود.
/// </para>
///
/// <para>
/// کنترل همزمانی خوش‌بینانه (<c>RowVersion</c>) در موجودیت‌هایی گذاشته می‌شود
/// که ویرایش هم‌زمانشان واقعاً رخ می‌دهد (مثل <c>Item</c>)، نه در این کلاس؛
/// چون هر ستون rowversion یک هزینهٔ ذخیره‌سازی و مهاجرت دارد.
/// </para>
/// </summary>
public abstract class BaseEntity
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
