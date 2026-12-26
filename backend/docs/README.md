# مستندات بک‌اند

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

این پوشه قواعد و توضیح‌های لایهٔ سرور است. قواعد مشترک پروژه (قرارداد خطا،
امنیت کلان، نرخ) در [`../../docs`](../../docs/README.md) قرار دارد و این‌جا فقط
جزئیات پیاده‌سازی بک‌اند آمده است.

| سند | موضوع |
| --- | --- |
| [SKILL.md](./SKILL.md) | **دستورالعمل عملیاتی عامل** — قواعد، دستور پخت، تله‌ها، ثبت مستند |
| [ARCHITECTURE.md](./ARCHITECTURE.md) | لایه‌ها، جریان درخواست، جای هر کد |
| [CODING-RULES.md](./CODING-RULES.md) | قواعد کدنویسی، async، اعتبارسنجی، مخزن |
| [ERROR-HANDLING.md](./ERROR-HANDLING.md) | استثناها، Middleware، پاسخ خطا |
| [SECURITY.md](./SECURITY.md) | JWT، Refresh، مجوز، هدرها، رازها |
| [RATE-LIMITING.md](./RATE-LIMITING.md) | سیاست‌های نرخ و نحوهٔ اعمال |
| [PERSISTENCE.md](./PERSISTENCE.md) | EF Core، مهاجرت، حذف نرم، هم‌زمانی |
| [DB-MIGRATIONS.md](./DB-MIGRATIONS.md) | تغییرات لازم دیتابیس روی سرور: SQL دقیق، اجرا، بازگشت، ری‌ست |
| [API-CONTRACT.md](./API-CONTRACT.md) | فهرست Endpointها و قراردادها |
| [TESTING.md](./TESTING.md) | ساختار تست و الگوها |
| [ONBOARDING.md](./ONBOARDING.md) | روز اول و افزودن یک فیچر کامل |
| [TEMPLATES.md](./TEMPLATES.md) | کدهای آمادهٔ کپی |

## نقشهٔ پروژه‌ها

| پروژه | خروجی | نکته |
| --- | --- | --- |
| `1.Core` | `Clinic.Core.dll` | بدون EF/ASP.NET |
| `2.Application` | `Clinic.Application.dll` | UseCase + DTO + Validator |
| `3.Infrastructure` | `Clinic.Infrastructure.dll` | EF Core، JWT، bcrypt |
| `4.EndPoints` | `Clinic.API` | نقطهٔ ورود و ترکیب DI |
| `Tests` | `Clinic.Tests` | xUnit |

## دستورهای روزمره

```powershell
dotnet build Clinic.sln
dotnet test Clinic.sln
dotnet run --project 4.EndPoints/Clinic.API
dotnet ef migrations add <Name> --project 3.Infrastructure/Clinic.Infrastructure --startup-project 4.EndPoints/Clinic.API
dotnet ef database update --project 3.Infrastructure/Clinic.Infrastructure --startup-project 4.EndPoints/Clinic.API
```

## قانون شمارهٔ یک

> اگر برای نوشتن یک فیچر مجبوری `1.Core` را به EF Core یا ASP.NET وابسته کنی،
> طراحی را عوض کن؛ نه وابستگی را.
