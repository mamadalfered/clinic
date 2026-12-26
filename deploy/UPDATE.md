# به‌روزرسانی استقرار IIS — iFarm Plus

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

این پوشه اسکریپت‌های انتشار و به‌روزرسانی سایت را نگه می‌دارد.

## فایل‌ها

| فایل | کار |
| --- | --- |
| `install-iis.ps1` | نصب اولیه: build، ساخت سایت/AppPool، ACL، مهاجرت و smoke |
| `update-iis.ps1` | به‌روزرسانی روزمره (کل، فقط فرانت، فقط بک‌اند، فقط مهاجرت) |
| `publish-iis.ps1` | build فرانت + publish بک‌اند به `deploy/out` و ساخت `.env` |
| `migrate-db.ps1` | اجرای مهاجرت‌های EF Core روی دیتابیس زنده |
| `dotNetHelpers.ps1` | پیدا کردن `dotnet` و نصب `dotnet-ef` |
| `iis/web.config` | قواعد SPA fallback، پروکسی `/api` و `/health` و هدرها |

## به‌روزرسانی کامل (پیش‌فرض)

```powershell
powershell -ExecutionPolicy Bypass -File .\deploy\update-iis.ps1
```

این کار فرانت را build، بک‌اند را publish، فایل‌ها را با `robocopy /MIR`
کپی و مهاجرت‌ها را اجرا می‌کند؛ سپس AppPool را restart و smoke test می‌زند.

**حفظ‌شده‌ها:** `api\uploads`، `api\logs`، `api\.env` و `api\web.config`.

## گزینه‌ها

```powershell
# فقط فرانت (بدون توقف API)
.\deploy\update-iis.ps1 -FrontendOnly

# فقط بک‌اند (بدون build فرانت)
.\deploy\update-iis.ps1 -BackendOnly

# فقط مهاجرت دیتابیس
.\deploy\update-iis.ps1 -MigrateOnly

# استفاده از خروجی publish قبلی (بدون build)
.\deploy\update-iis.ps1 -SkipPublish

# بدون مهاجرت یا بدون smoke
.\deploy\update-iis.ps1 -SkipMigrate -SkipSmokeTest
```

پارامترهای مسیر/پورت قابل تغییرند:

```powershell
.\deploy\update-iis.ps1 -SiteRoot 'D:\sites\ifarm' -Port 8088 `
  -SiteName ifarm -SitePool ifarm-web -ApiPool ifarm-api
```

## نصب اولیه روی سرور تازه

```powershell
.\deploy\install-iis.ps1 `
  -ConnectionString 'Server=localhost;Database=iFarmDb;User Id=ifarm_app;Password=***;TrustServerCertificate=True;MultipleActiveResultSets=True;Encrypt=True' `
  -PublicOrigin 'http://ifarmplus.ir' -Environment Production
```

پیش‌نیازها: IIS، URL Rewrite، ARR (برای پروکسی)، ASP.NET Core Hosting
Bundle 8.x، .NET 8 SDK، Node.js 24.x و SQL Server.

## مهاجرت دستی

```powershell
.\deploy\migrate-db.ps1                 # همهٔ مهاجرت‌های باقی‌مانده
.\deploy\migrate-db.ps1 -List          # فهرست مهاجرت‌ها
.\deploy\migrate-db.ps1 -Migration A17_ChecklistActions
```

رشتهٔ اتصال از `C:\inetpub\ifarm\api\.env` خوانده می‌شود؛ برای محیط دیگر
`-SiteRoot` یا `-ConnectionString` بدهید.

## تغییرات این نسخه (A27)

- مهاجرت `A27_CourseProgressAndRoleUpgrades`: جدول‌های `LessonWatchProgresses`
  و `RoleUpgradeRequests` و پرکردن ویدئوی نمونهٔ سرفصل‌های خالی.
- مهاجرت `A28_TicketSupportTools`: تخصیص تیکت، یادداشت داخلی و پاسخ آماده.
- مهاجرت `A29_ReportsAndVerification`: گزارش تخلف و تأیید هویت + وضعیت تأیید دامداری.
- پنل پشتیبان: منوی فیلترشده، چت `/admin/chat`، صف گزارش/تأیید هویت و ابزار تیکت.
- `POST /api/chat/conversations` برای بازکردن گفت‌وگو با گیرندهٔ مشخص.
- پیشرفت تماشای دوره و ادامه از آخرین موقعیت.
- درخواست ارتقای نقش + صف تأیید ادمین.
- عمر Refresh Token برای نشست ۷روزه (sliding) تنظیم شد.

پس از استقرار، migration را (در صورت نیاز) با `migrate-db.ps1` اجرا و
`update-iis.ps1` را برای هر دو بخش بزنید.

## پنل تست OTP (موقت)

پایین صفحهٔ `/login` یک پنل «تست OTP» اضافه شده است. با وارد کردن کلید
`Otp__TestPanelKey` (که فقط در `api\.env` سرور است) کد یک نقش نمایشی برای
هر نقش نشان داده می‌شود و هر ۱۲۰ ثانیه خودکار تمدید می‌شود. برای محدودکردن
عمر خود کلید، `Otp__TestPanelKeyValidUntil` را با یک تاریخ ISO تنظیم کنید؛
پس از آن تاریخ endpoint پنل ۴۰۴ می‌دهد. برای ورود،
دکمهٔ **«ورود»** کنار همان ردیف را بزنید؛ نیازی به زدن «دریافت کد تأیید»
در فرم اصلی نیست (آن دکمه کد تازه می‌سازد و کد پنل را باطل می‌کند).
اگر از فرم اصلی استفاده می‌کنید، بعد از واردکردن موبایل روی
**«کد را قبلاً گرفته‌ام»** بزنید تا کد تازه ساخته نشود.
کشور فرم ورود به‌صورت پیش‌فرض ایران (`+98`) است.

این پنل برای تست دستی نقش‌هاست، پیامک نمی‌فرستد و کدها را در لاگ ثبت نمی‌کند.

```powershell
# بعد از پایان تست: کلید را حذف و API را restart کنید
notepad C:\inetpub\ifarm\api\.env    # حذف خط Otp__TestPanelKey
Restart-WebAppPool ifarm-api
```

بدون کلید، Endpoint پنل ۴۰۴ می‌دهد و کدی نمایش داده نمی‌شود.

> در حین تست، `RateLimiting__AuthEndpoints__PermitLimit` موقتاً روی ۳۰
> تنظیم شده تا ورود همهٔ نقش‌ها در یک دقیقه ممکن باشد. بعد از تست به ۵
> برگردانید و API را restart کنید.

## چیدمان فعلی سرور

| مورد | مقدار |
| --- | --- |
| Site فرانت | `ifarm` → `http://*:8088` و `http://*:80` |
| Site API | `ifarm-api` → `http://127.0.0.1:7000` |
| AppPoolها | `ifarm-web` / `ifarm-api` (No Managed Code) |
| مسیرها | `C:\inetpub\ifarm\web` و `C:\inetpub\ifarm\api` |
| محیط | `Production` در `api\web.config` |

> بعد از هر تغییر متن/ترجمه، `npm run check:i18n` و پس از تغییرات UI،
> `npm run check` را اجرا کنید؛ `update-iis.ps1` فقط build/publish می‌کند.
