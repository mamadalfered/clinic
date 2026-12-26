---
name: clinic-security
description: Security operating guide for the Clinic project (ASP.NET Core 8 API + React 19 SPA + Nginx/Docker deployment). Covers the two-layer authorization rule, permission catalog mirroring, JWT/refresh handling, rate limiting and client-IP trust, secret handling, error/log disclosure, frontend token/XSS risks, deployment headers, the verification recipe and the honest residual-risk registry.
whenToUse: Use before adding or reviewing any endpoint that reads/writes protected data, touching auth/token/permission code, changing rate limits or security headers, handling secrets, reviewing a vulnerability, or preparing a production deployment.
---

# SKILL — امنیت پروژه

**قبل از هر تغییر امنیتی این را بخوان.** این سند مکمل
[`../SECURITY.md`](../SECURITY.md) و [`../RATE-LIMITING.md`](../RATE-LIMITING.md)
است؛ در تعارض، کد فعلی + ADR مرجع‌اند و باید همین سند اصلاح شود.

## ۰) حالت کار

| حالت | نشانه | کار |
| --- | --- | --- |
| Audit | «بررسی امنیتی» | چک‌لیست‌های §۲–§۴، گزارش با `file:line` و شدت |
| Fix | آسیب‌پذیری/یافته | بازتولید → رفع در منبع → تست رگرسیون → §۵ → ثبت ریسک |
| Extend | Endpoint/فیچر جدید | §۱ و §۲.۲ **قبل** از نوشتن کنترلر |
| Verify | «سبز است؟» | فقط §۵ با خروجی واقعی |

## ۱) قواعد غیرقابل‌مذاکره

1. **هیچ تصمیم امنیتی به مقدار تحت کنترل کلاینت تکیه نمی‌کند.**
   - IP: فقط `HttpContext.Connection.RemoteIpAddress`؛ `X-Forwarded-For` تنها
     از طریق `UseForwardedHeaders` + `KnownProxies`/`KnownNetworks` معتبر و
     `ForwardLimit=1`.
   - مسیر/شناسه: اعتبارسنجی و محدودسازی؛ هرگز مسیر کلاینت مستقیم به فایل‌سیستم
     (در Clinic آپلود نداریم؛ اگر اضافه شد، این قاعده).
2. **مجوز دو لایه است و هر دو اجباری‌اند:** Policy برای «چه کاری»، بررسی
   مالکیت/داده در UseCase برای «کدام ردیف». Policy تنها کافی نیست.
3. **فقط Policyهای `Perm:<key>` از کاتالوگ.** هر Endpoint غیرعمومی
   `[Authorize]`/Policy دارد. کلید دستی/جادویی ممنوع.
4. **راز پیش‌فرض قابل استفاده ندارد.** `Jwt:Key` ≥۳۲ کاراکتر و از محیط؛
   برنامه بدون آن بالا نمی‌آید. `VITE_*` راز نیست.
5. **خطا به کلاینت داخلیات را نمی‌گوید.** پیام عمومی + `correlationId`؛
   جزئیات/stack فقط لاگ و فقط Development در `details`.
6. **دادهٔ عبوری از مرز اعتماد برای مقصدش escape می‌شود:** HTML، CSV، SQL
   (پارامتری/EF)، نام فایل.
7. **هر رفع امنیتی تست رگرسیون دارد** (یا اگر هنوز هارنس یکپارچگی نیست،
   اثبات دستی مستند با خروجی).
8. **ریسک پذیرفته‌شده در رجیستری §۶ ثبت می‌شود** و «رفع‌شده» گزارش نمی‌شود.

## ۲) چک‌لیست بک‌اند

### ۲.۱ احراز هویت

- JWT: امضا/issuer/audience/lifetime، `ClockSkew = Zero`،
  `MapInboundClaims=false`؛ Access ۱۵ دقیقه.
- Refresh: فقط SHA-256 در DB؛ چرخش در هر استفاده؛ استفادهٔ مجدد = ابطال همهٔ
  نشست‌ها + حسابرسی.
- bcrypt work factor 12؛ رمز هرگز برنمی‌گردد/لاگ نمی‌شود.
- خروج: ابطال Refresh جاری؛ «همهٔ دستگاه‌ها» همه را باطل می‌کند.
- `SecurityStamp` (`sst`) در توکن؛ تغییر رمز/نقش باید نشست را بی‌اعتبار کند.

### ۲.۲ مجوزدهی

- Policy = `PermissionKeys.PolicyPrefix + key`.
- برای هر خواندن/نوشتن با شناسه: مالکیت در UseCase بررسی شود
  (`Get/Delete` با بررسی مالکیت، الگوی فعلی `MediaFile`).
- نقش‌ها فقط بستهٔ مجوزند؛ در کد `role == "admin"` ننویس.
- مجوز در توکن پخته می‌شود؛ ابطال فوری تا انقضا ممکن نیست (ریسک R4).
- کاربر غیرمجاز باید ۴۰۳ بگیرد، نه ۵۰۰؛ نبود رکورد ۴۰۴.

### ۲.۳ نرخ و سوءاستفاده

- سیاست‌ها: Global 100/min/IP، `auth-strict` ۵/min، `write-strict` ۳۰/min،
  `upload-strict` ۱۰/min (آپلود فعلاً نداریم).
- `UseRateLimiter` **قبل از** `UseAuthentication` است؛ پس ۴۰۱ هم سهمیه
  مصرف می‌کند — تست نرخ را با درخواست معتبر/انتظار درست انجام بده.
- `/health*` معاف است؛ معافیت جدید فقط با دلیل.
- پشت پروکسی، `ForwardedHeaders:KnownProxies`/`KnownNetworks` را پر کن و
  Nginx را روی `$remote_addr` بگذار؛ وگرنه سقف مشترک یا IP جعلی.

### ۲.۴ اعتبارسنجی و داده

- شکل/طول/بازه → FluentValidation؛ قاعدهٔ وابسته به وضعیت → UseCase.
- DTO صریح؛ هرگز بدنه را روی موجودیت map نکن (mass assignment).
- Soft delete فیلتر سراسری دارد؛ `IgnoreQueryFilters` فقط در گزارش مجاز.
- `RowVersion` → ۴۰۹؛ پیام «بازخوانی» نه تلاش خودکار.
- SQL پارامتری/EF؛ هیچ رشتهٔ SQL با ورودی کلاینت.

### ۲.۵ رمزنگاری و رازها

- رمز: bcrypt 12. توکن Refresh: SHA-256 + مقایسه.
- `.env` محلی (gitignored)، متغیر محیطی در استقرار.
- رشتهٔ اتصال تولید: TLS معتبر؛ `TrustServerCertificate=True` فقط نمونهٔ
  توسعه (ریسک R3).
- کاربر DB حداقل دسترسی؛ `sa` فقط در compose نمونه.

### ۲.۶ لاگ، خطا، هدرها

- Serilog ساختاریافته؛ بدون رمز/توکن/بدنهٔ درخواست/دادهٔ شخصی.
- `GlobalExceptionMiddleware` تنها شکل‌دهندهٔ خطاست؛ `Response.HasStarted`
  را چک می‌کند.
- هدرها: `nosniff`, `DENY`, `Referrer-Policy`, `Permissions-Policy`,
  CSP سخت API, `noindex`; Kestrel `AddServerHeader=false`.
- Swagger و Seed فقط Development؛ `Database:MigrateOnStartup` در تولید false.
- CORS فقط originهای صریح؛ `*` با credentials ممنوع.

### ۲.۷ وابستگی‌ها

```powershell
dotnet list package --vulnerable --include-transitive
```

یافتهٔ بحرانی/بالا = توقف انتشار. ارتقا در PR جدا با دلیل.

## ۳) چک‌لیست فرانت

- توکن‌ها در `localStorage` → XSS = تصاحب حساب (ریسک پذیرفته‌شده R1).
  هیچ sink جدیدی این را بدتر نکند.
- `dangerouslySetInnerHTML`/`innerHTML`/`document.write` با دادهٔ کاربر ممنوع.
- لینک خارجی `rel="noopener noreferrer"`؛ `window.open` → `opener=null`.
- توکن/شناسهٔ حساس در query string نگذار (تاریخچه/Referer/لاگ).
- خطا فقط پیام `AppError`؛ متن خام سرور/stack نمایش نده.
- لاگ HTTP فقط با `VITE_ENABLE_HTTP_LOG=true` و در تولید خاموش.
- CSP و هدرهای SPA از Nginx می‌آید، نه API؛ `connect-src` فقط origin واقعی.
- `npm audit` تمیز؛ باندل بدون source map/secret/لاگ پرحرف.
- `Can`/`RequirePermission` فقط UX؛ سرور منبع حقیقت است.

## ۴) استقرار

- TLS همه‌جا + HSTS + ریدایرکت HTTP→HTTPS.
- پروکسی `X-Forwarded-For/Proto` را درست بفرستد و در
  `KnownProxies`/`KnownNetworks` باشد.
- CORS صریح؛ `AllowedHosts` در تولید `*` نباشد.
- اپ غیر root (Dockerfile `USER $APP_UID`)، DB غیر `sa`.
- `.env`، `appsettings*.json`، `logs/`، `backups/` از دسترس استاتیک خارج.
- پشتیبان‌گیری رمزگذاری‌شده/محدود؛ بازیابی آزمایش‌شده.
- اسکن وابستگی/ایمیج در CI.

## ۵) تأیید (خروجی واقعی را بچسبان)

```powershell
cd backend
dotnet build Clinic.sln --nologo
dotnet test Clinic.sln --nologo
dotnet list package --vulnerable --include-transitive

cd ..\front
npm run check
npm run build
npm audit

cd ..
node scripts/check-docs.mjs
```

دستی (حداقل یک‌بار برای هر تغییر امنیتی):

- بدون توکن → ۴۰۱ با `ApiResponse`.
- توکن کاربر عادی + قلم دیگران → ۴۰۳ (Get/Update/Delete).
- شناسهٔ ناموجود → ۴۰۴؛ بدنهٔ نامعتبر → ۴۰۰ با پیام فارسی.
- ورود غلط تکراری → ۴۲۹ + `Retry-After` (پس از ۵ تلاش).
- `/health` و `/health/live` بدون احراز و بدون ۴۲۹.
- پاسخ خطا `correlationId` دارد و در لاگ همان است.

## ۶) رجیستری ریسک‌های باقی‌مانده (صادق نگه دار)

| # | ریسک | چرا باز است | برنامه |
| --- | --- | --- | --- |
| R1 | Access/Refresh در `localStorage` | XSS = تصاحب حساب؛ مهاجرت به کوکی HttpOnly نیازمند ADR و تغییر bootstrap | کوکی `HttpOnly; Secure; SameSite` + CSRF؛ ADR اول |
| R2 | Rate limit درون‌حافظه‌ای | چند نمونه = سهمیهٔ جدا | `IDistributedCache`/Redis |
| R3 | Compose نمونه با `sa` و `TrustServerCertificate=True` | فقط محیط نمونه | کاربر DB کم‌دسترسی + گواهی معتبر |
| R4 | مجوز/نقش تا انقضای Access معتبر است | Policy از Claim می‌خواند | `securityStamp`/token version در هر درخواست یا refresh اجباری |
| R5 | حسابرسی best-effort است | شکست Audit عملیات اصلی را متوقف نمی‌کند | اگر سیاست «حسابرسی اجباری» شد، با تراکنش اصلی ببند |
| R6 | OTP ورود پیاده شده ولی Captcha/2FA ندارد | `OtpCode` + سقف تلاش، بدون Captcha | برای پروژهٔ حساس: Captcha روی درخواست کد + TOTP برای نقش‌های ادمین |
| R7 | آپلود فایل وجود ندارد | خارج از دامنهٔ قالب | اگر اضافه شد: سقف حجم قبل از بافر، allow-list پسوند/MIME، magic number، نام `{Guid}_…`، ریشهٔ خصوصی، بررسی مالکیت دانلود |
| R8 | تست یکپارچگی مجوزها/نقش×Endpoint نیست | هارنس `WebApplicationFactory` آماده است ولی تست نوشته نشده | تست ۴۰۱/۴۰۳/۴۰۴ + جدول تولیدشده |
| R9 | Seed مدیر پیش‌فرض در Development | برای شروع سریع | در تولید `SeedOnStartup=false` و رمز عوض |
| R10 | `details` خطا در Development | دیباگ | در تولید همیشه `null` (فعل موجود) |

## ۷) شدت و قالب گزارش

| شدت | تعریف |
| --- | --- |
| CRITICAL | دور زدن احراز/مجوز یا تصاحب کامل بدون پیش‌شرط |
| HIGH | خواندن/نوشتن دادهٔ دیگران، افشای راز، حذف برگشت‌ناپذیر |
| MEDIUM | ضعف مرز با پیش‌شرط، افشای داخلی، نبود یکپارچگی |
| LOW | سخت‌سازی، پیام/جزئیات، دفاع لایه‌ای |

قالب: `[SEVERITY] file:line — مشکل · حملهٔ مشخص · رفع · اثبات`.
هیچ ریسک باقی‌مانده را «رفع‌شده» ننویس؛ هیچ رفع بدون خروجی دستور ننویس.
