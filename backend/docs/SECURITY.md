# امنیت بک‌اند

> مدل تهدید و چک‌لیست کلان در [`../../docs/SECURITY.md`](../../docs/SECURITY.md)
> است. این سند جزئیات پیاده‌سازی است.

## ۱) تنظیمات JWT

```json
"Jwt": {
  "Key": "",
  "Issuer": "ClinicAPI",
  "Audience": "ClinicApp",
  "AccessTokenExpiryMinutes": 15,
  "RefreshTokenExpiryDays": 7
}
```

- `Key` از `.env` (`Jwt__Key`) یا Secret Manager؛ حداقل ۳۲ کاراکتر؛ برنامه
  بدون آن بالا نمی‌آید.
- امضا: HMAC-SHA256 با `SymmetricSecurityKey`.
- `ValidateIssuer/Audience/Lifetime` روشن؛ `ClockSkew = TimeSpan.Zero`.
- `MapInboundClaims = false` تا نام Claimها (`sub`, `role`, `perm`) دست‌نخورده
  بماند.
- `SecurityStamp` (`sst`) در توکن است و با تغییر رمز/نقش باید باطل شود.

## ۲) Claimها

| Claim | معنا |
| --- | --- |
| `sub` | شناسهٔ کاربر (Guid) |
| `name` | نام نمایشی |
| `email` | ایمیل |
| `role` | نقش‌ها (چند مقدار) |
| `perm` | مجوزها (چند مقدار) |
| `sst` | SecurityStamp |

- بررسی مجوز فقط از `perm` است، نه `role`.
- `ICurrentUser` (`HttpUserContext`) این Claimها را به `UserId`, `Email`,
  `Permissions`, `IpAddress`, `UserAgent` تبدیل می‌کند.

## ۳) Refresh Token

- مقدار تصادفی ۶۴ بایتی (Base64Url)؛ در DB فقط `SHA-256` آن ذخیره می‌شود.
- هر Refresh، توکن قبلی را `RevokedAt` می‌زند و توکن جدید می‌سازد (چرخش).
- اگر توکن **مصرف‌شده** دوباره بیاید: نشانهٔ سرقت → همهٔ نشست‌های کاربر باطل +
  حسابرسی `access-denied`.
- توکن منقضی/باطل → ۴۰۱ با پیام یکسان.
- خروج: ابطال توکن جاری؛ `allDevices=true` → همهٔ نشست‌ها.

## ۴) رمز عبور

- bcrypt (`BCrypt.Net-Next`) با work factor 12.
- `IPasswordHasher.Verify` مقایسهٔ ثابت‌زمان دارد (خود bcrypt).
- `NeedsRehash` برای ارتقای cost در آینده.
- رمز هرگز لاگ/برگشت داده نمی‌شود.
- حداقل طول در Validator (۸ کاراکتر) + قواعد پیچیدگی را در پروژهٔ واقعی
  اضافه کن (NIST: طول مهم‌تر از ترکیب نمادها).

## ۵) مجوز

- `PermissionKeys` منبع حقیقت؛ Policy با پیشوند `Perm:`.
- `PermissionAuthorizationHandler` بررسی می‌کند Claim `perm` شامل
  `Requirement.Permission` باشد.
- `[Authorize]` در سطح کنترلر + Policy در اکشن.
- مالکیت در UseCase (مثال: `Get/Update/Delete` قلم).
- **هر دو لازم‌اند:** Policy برای «چه کاری»، UseCase برای «روی کدام ردیف».

## ۶) هدرها و CORS

- `SecurityHeadersMiddleware` (nosniff, DENY, Referrer-Policy, Permissions-Policy,
  CSP سخت برای API, noindex).
- `AddServerHeader=false` در Kestrel.
- CORS توسعه: localhost:5173. تولید: فقط `Cors:AllowedOrigins`؛
  `ProductionConfigurationValidator` مقدار خالی/`*` را رد می‌کند.
- `ForwardedHeaders` فقط با `KnownProxies`/`KnownNetworks` معتبر و
  `ForwardLimit=1` (وگرنه IP جعلی → دور زدن rate limit). Nginx مقدار
  `X-Forwarded-For` را جایگزین می‌کند، نه append.

## ۷) دادهٔ اولیه

- `DbInitializer` فقط در `Development` Seed می‌کند (گارد دوم).
- `Seed:AdminPassword` را در محیط واقعی از env بگیر و بعد از اولین ورود عوض
  کن؛ یا Seed را کامل خاموش کن.
- دادهٔ نمایشی Seed (ADR-021) فقط توسعه.

## ۸) مهاجرت و تولید

- `Database:MigrateOnStartup=false` در تولید؛ مهاجرت مرحلهٔ استقرار.
- کاربر DB با حداقل دسترسی (نه `sa`، نه `db_owner`).
- `Swagger` فقط Development.
- HTTPS اجباری (`Https:Redirect=true` در تولید).

## ۹) چک‌لیست امنیتی بک‌اند

- [ ] `Jwt:Key` تصادفی، ≥۳۲، خارج از مخزن
- [ ] `ClockSkew=0` و اعتبارسنجی issuer/audience
- [ ] Refresh فقط هش‌شده در DB؛ چرخش و تشخیص استفادهٔ مجدد
- [ ] هر Endpoint محافظت‌شده Policy دارد
- [ ] مالکیت در UseCase بررسی می‌شود (نه فقط Policy)
- [ ] Seed و Swagger در تولید خاموش
- [ ] CORS محدود، ForwardedHeaders با پروکسی مشخص
- [ ] هدرهای امنیتی روی پاسخ خطا هم دیده می‌شوند
- [ ] لاگ بدون دادهٔ حساس
- [ ] وابستگی‌ها بدون آسیب‌پذیری بحرانی
