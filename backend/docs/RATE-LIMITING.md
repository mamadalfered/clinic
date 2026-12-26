# محدودیت نرخ در بک‌اند

## ۱) پیاده‌سازی

در `Program.cs`:

- `builder.Services.AddRateLimiter(...)` با `RejectionStatusCode = 429`.
- `GlobalLimiter`: پارتیشن بر اساس IP، پنجرهٔ ثابت. مسیر `/health*` بدون
  محدودیت.
- سیاست‌های نام‌دار: `auth-strict`, `write-strict`, `upload-strict`.
- `OnRejected`: پاسخ `ApiResponse` + هدر `Retry-After`.

```csharp
[HttpPost("login")]
[AllowAnonymous]
[EnableRateLimiting("auth-strict")]
```

- `[EnableRateLimiting]` روی اکشن یا کنترلر.
- `[DisableRateLimiting]` فقط برای Endpointهای داخلی/سلامت با دلیل مستند.

## ۲) تنظیمات

```json
"RateLimiting": {
  "General": { "PermitLimit": 300, "WindowMinutes": 1 },
  "AuthEndpoints": { "PermitLimit": 5, "WindowMinutes": 1 },
  "WriteEndpoints": { "PermitLimit": 30, "WindowMinutes": 1 },
  "UploadEndpoints": { "PermitLimit": 10, "WindowMinutes": 1 }
}
```

- `ReadLimit` مقدار را می‌خواند و در صورت صفر/منفی/نبود، پیش‌فرض امن را
  برمی‌گرداند.
- تغییر مقدار نیاز به ری‌استارت دارد (پیکربندی زمان راه‌اندازی خوانده می‌شود).

## ۳) IP واقعی

```csharp
app.UseForwardedHeaders();
```

- `ForwardedHeaders:KnownProxies` (IP) و/یا `KnownNetworks` (CIDR) باید
  پروکسی/Nginx را داشته باشند. در Compose از `KnownNetworks` با زیرشبکهٔ
  ثابت استفاده می‌شود (`172.28.0.0/24`)؛ بازهٔ وسیعی مثل `172.16.0.0/12`
  را قابل اعتماد نکن.
- `ForwardLimit = 1` است (فقط یک hop، همان Nginx). Nginx باید
  `X-Forwarded-For $remote_addr` بفرستد (نه `$proxy_add_x_forwarded_for`)
  تا زنجیرهٔ جعلی سمت کلاینت پذیرفته نشود.
- بدون این تنظیم، `RemoteIpAddress` همان پروکسی است و **همهٔ کاربران یک
  سهمیه** دارند؛ سقف `auth-strict` هم برای کل سامانه ۵/دقیقه می‌شود.
- هرگز `X-Forwarded-For` را بدون پروکسی مورد اعتماد باور نکن (جعل IP →
  دور زدن محدودیت). پورت `api` در Compose نباید منتشر شود.
- سنجش: بعد از تغییر، فیلد `ClientIp` در Serilog باید IP واقعی کلاینت را
  نشان دهد، نه IP کانتینر Nginx.

## ۴) سقف‌ها و انتخاب سیاست

| مسیر | سیاست | دلیل |
| --- | --- | --- |
| `POST /api/auth/login` | `auth-strict` | جلوگیری از رمزشکنی |
| `POST /api/auth/refresh` | `auth-strict` | جلوگیری از آبشار تمدید |
| `POST /api/files` | `upload-strict` | آپلود گران است |
| `DELETE /api/files/{id}`، `POST /api/auth/otp/request` | `write-strict`/`auth-strict` | نوشتن/OTP |
| `/health*` | بدون محدودیت | probe نباید ۴۲۹ بگیرد |

> ⚠️ برای آپلود، علاوه بر نرخ، سقف حجم و نوع MIME را جدا اعمال کن؛ نرخ
> جای محدودیت حجم را نمی‌گیرد.

## ۵) آزمون دستی

```powershell
1..8 | ForEach-Object {
  try {
    $r = Invoke-WebRequest -Method Post http://127.0.0.1:7000/api/auth/login `
      -Body '{"email":"x@y.z","password":"12345678"}' -ContentType 'application/json'
    $r.StatusCode
  } catch { [int]$_.Exception.Response.StatusCode }
}
```

انتظار: چند ۴۰۱ و سپس ۴۲۹؛ هدر `Retry-After` باید ست باشد.

## ۶) محدودیت‌های این پیاده‌سازی

- **درون‌حافظه‌ای**: با چند نمونه، هر نمونه سهمیهٔ جدا دارد. برای سقف
  سراسری، `IDistributedCache` (Redis) + پارتیشن توزیع‌شده لازم است.
- شمارش بر اساس IP است؛ پس از احراز هویت می‌توان پارتیشن را به `userId`
  تغییر داد (کاربران پشت NAT اذیت نشوند).
- Fixed Window در مرز پنجره می‌تواند تا دو برابر سقف اجازه دهد؛ برای دقت
  بیشتر Sliding Window/Token Bucket.
- محدودیت نرخ جای lockout حساب را نمی‌گیرد.

## ۷) افزودن سیاست جدید

1. در `appsettings.json` بخش `RateLimiting:<Name>` را اضافه کن.
2. در `Program.cs` با `AddFixedPolicy(options, "<name>", limit)` ثبت کن.
3. در کنترلر `[EnableRateLimiting("<name>")]`.
4. در `docs/RATE-LIMITING.md` و همین سند جدول را به‌روز کن.
5. تست دستی بگیر (۴۲۹ + Retry-After + شکل پاسخ).
