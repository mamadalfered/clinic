# امنیت

> این سند مدل تهدید و تصمیم‌های امنیتی **قالب** را توضیح می‌دهد و بخش‌های
> مجوز/نقش آن با وضعیت جاری کلینیک هم‌تراز شده است. جزئیات لایه در
> [`backend/docs/SECURITY.md`](../backend/docs/SECURITY.md) و
> [`front/docs/SECURITY.md`](../front/docs/SECURITY.md) است.

## ۱) مدل تهدید (خلاصه)

| تهدید | کنترل |
| --- | --- |
| حدس رمز / حملهٔ خودکار | bcrypt (work factor 12) + `auth-strict` + پیام یکسان |
| سرقت توکن دسترسی | عمر کوتاه، امضای HMAC، `ClockSkew=0` |
| سرقت Refresh Token | ذخیرهٔ هش‌شده، چرخش در هر استفاده، تشخیص استفادهٔ مجدد → ابطال همهٔ نشست‌ها |
| افزایش سطح دسترسی | مجوز کلیدمحور در سرور (`Perm:<key>`)، نه بررسی نقش در فرانت |
| دسترسی به دادهٔ بیمار (IDOR) | Policy برای «چه کاری» + بررسی مالکیت در UseCase برای «کدام ردیف» |
| افشای دادهٔ پزشکی | دسترسی فقط «لازم برای کار»؛ حذف نرم؛ `AuditLog` مشاهده/تغییر پرونده |
| XSS | React escaping، عدم `dangerouslySetInnerHTML`، CSP سمت API |
| Clickjacking | `X-Frame-Options: DENY` + `frame-ancestors 'none'` |
| MIME sniffing | `X-Content-Type-Options: nosniff` |
| افشا در خطا | پیام عمومی + شناسهٔ ردیابی؛ جزئیات فقط در لاگ |
| CSRF | توکن در هدر `Authorization` (نه کوکی)؛ CORS محدود |
| لو رفتن راز در مخزن | `appsettings` خالی + `.env` در gitignore + اعتبارسنجی fail-fast |

**خارج از محدوده:** محافظت در برابر بدافزار روی دستگاه کاربر، امنیت فیزیکی،
رمزنگاری داده در حالت سکون (در صورت نیاز TDE/Always Encrypted اضافه شود — برای
فیلدهای حساس کلیدی چون کد ملی توصیه می‌شود).

## ۲) احراز هویت

```
POST /api/auth/otp/request  { mobile, purpose? }
  → نرمال‌سازی موبایل → کد ۶ رقمی CSPRNG → ذخیرهٔ هش + انقضا + هدف + IP → ISmsSender
POST /api/auth/otp/verify   { mobile, code, purpose? }
  → درست: مصرف یک‌باره + ساخت/بازیابی کاربر + صدور توکن
  → غلط: Attempts++ (سقف ۵)
```

- **ورود بیمار با OTP است**؛ ورود رمزی فقط بوت‌استرپ ادمین/مدیر است.
- اولین ورود، کاربر را بدون نقش می‌سازد؛ نقش در `POST /api/auth/complete-profile`
  انتخاب می‌شود و توکن تازه برمی‌گردد.
- `GET /api/auth/roles` نقش‌های قابل انتخاب خودکار را می‌دهد
  (`Roles.SelfSelectable`)؛ `admin`/`manager` از این مسیر قابل انتخاب نیستند.
- Access Token: HMAC-SHA256، شامل `sub, name, email, mobile, role, perm, sst`.
- Refresh Token: رشتهٔ تصادفی؛ فقط هش در DB؛ استفادهٔ مجدد → ابطال همهٔ نشست‌ها.
- SecurityStamp: تغییر رمز/نقش/وضعیت، توکن‌های قبلی را باطل می‌کند.
- کد OTP هرگز خام در DB نیست و در تولید در پاسخ/لاگ نمی‌آید.
- تغییر فیلد حساس مستقیم اعمال نمی‌شود؛ در `SensitiveChangeRequest` صف می‌شود.

## ۳) مجوزدهی

- کاتالوگ واحد: `PermissionKeys` (بک‌اند) و `core/access/permissions.js` (فرانت)؛
  `npm run check:permissions` هم‌خوانی را تضمین می‌کند.
- نقش‌ها فقط «بستهٔ مجوز» هستند: `admin`, `manager`, `user` (نگاشت در
  `RolePermissions`).
- Policyها به‌صورت `Perm:<key>` ساخته می‌شوند؛ کنترلر فقط
  `[Authorize(Policy = PermissionKeys.PolicyPrefix + PermissionKeys.<Key>)]`
  می‌گذارد.
- **مالکیت در UseCase** بررسی می‌شود؛ Policy جای آن را نمی‌گیرد. فرانت فقط برای
  UX دکمه/منو را مخفی می‌کند.

### کاتالوگ مجوز (۵ کلید)

| گروه | کلید | معنا |
| --- | --- | --- |
| بالینی | `care.read` | خواندن بیمار، پزشک، خدمت، برنامهٔ حضور، نوبت |
| بالینی | `care.write` | ثبت/ویرایش پذیرش، پزشک، برنامهٔ حضور، نوبت |
| بالینی | `care.pii` | مشاهدهٔ شمارهٔ تماس بیمار (فقط ادمین/مدیر/پذیرش/صندوق‌دار) |
| فایل | `files.upload` | آپلود و حذف فایل |
| فایل | `files.manage` | مدیریت فایل دیگران |

> کلیدهای دامنهٔ کلینیک (مالی، نسخه، گزارش، نقش‌های کلینیکی) در فازهای بعدی
> هم‌زمان در `PermissionKeys.cs` و `permissions.js` اضافه می‌شوند
> (جدول هدف در [`clinic-app-plan.md`](./clinic-app-plan.md) §۵٫۲).

### بستهٔ نقش

| نقش | بسته |
| --- | --- |
| `admin` | همهٔ کلیدها (`care.read/write/pii`, `files.upload/manage`) |
| `manager` | همان `admin` |
| `receptionist` / `cashier` | بستهٔ کارکنان + `care.pii` (نیاز به تماس بیمار) |
| `doctor` / `nurse` / `accountant` | بستهٔ کارکنان بدون `care.pii` (موبایل بیمار ⇒ `•••`) |
| `user` (بیمار) | `files.upload` (رفتار پایه) |

> مجوزهای ریزتر (مالکیت «نوبت‌های خودم» برای پزشک، جداکردن صندوق/مالی، …) در
> فازهای بعد با کلیدهای تازه در `PermissionKeys.cs` و `permissions.js` افزوده
> می‌شود (هدف در [`clinic-app-plan.md`](./clinic-app-plan.md) §۵٫۲). تا آن زمان
> نقش‌ها فقط «بستهٔ مجوز»‌اند و کنترل‌های مالکیت در UseCase سبز است.

## ۴) هدرهای امنیتی

`SecurityHeadersMiddleware` روی هر پاسخ: `X-Content-Type-Options: nosniff`،
`X-Frame-Options: DENY`، `Referrer-Policy: strict-origin-when-cross-origin`،
`Permissions-Policy`، `Content-Security-Policy` (API/JSON) و
`X-Robots-Tag: noindex, nofollow`. CSP صفحهٔ SPA در Nginx/میزبان (نمونه در
`deploy/nginx.conf`). `Server` header خاموش؛ HSTS فقط با HTTPS قطعی.

## ۵) CORS و پروکسی

- توسعه: `http://localhost:5173` و `http://127.0.0.1:5173`.
- تولید: فقط `Cors:AllowedOrigins`؛ `*` + Credentials ممنوع؛
  `ProductionConfigurationValidator` در تولید CORS خالی/`*` را رد می‌کند.
- تک‌دامنه: فرانت و API هم‌مبدأ (Nginx proxy) تا CORS لازم نشود.

## ۶) رازها و پیکربندی

- `Jwt:Key` حداقل ۳۲ کاراکتر؛ نبودش → بالا نیامدن (fail-fast).
- رشتهٔ اتصال با کاربر کم‌دسترسی (نه `sa`).
- لاگ نباید رمز/توکن/کد ملی خام داشته باشد.
- در تولید `Swagger` خاموش است.

## ۷) امنیت فرانت

- توکن در `localStorage`؛ ریسک XSS با escaping React و CSP کاهش می‌یابد.
- هیچ راز/کلیدی در `VITE_*` نگذار.
- `noopener noreferrer` برای لینک خارجی.
- خروج کامل هنگام ۴۰۱ تمدیدنشده.

## ۸) چک‌لیست پیش از تولید

- [ ] `Jwt:Key` تصادفی و ≥۳۲ کاراکتر، خارج از مخزن
- [ ] `Database:MigrateOnStartup=false`, `SeedOnStartup=false`
- [ ] CORS فقط دامنهٔ واقعی
- [ ] HTTPS اجباری + HSTS (در صورت اطمینان)
- [ ] Swagger خاموش
- [ ] کاربر DB کم‌دسترسی
- [ ] رمزنگاری فیلدهای حساس بیمار (کد ملی) — توصیه‌شده
- [ ] پشتیبان‌گیری و آزمون بازیابی
- [ ] لاگ متمرکز + هشدار ۵۰۰/۴۰۱ غیرعادی
- [ ] `npm audit` / `dotnet list package --vulnerable` بدون یافتهٔ بحرانی
- [ ] رمز پیش‌فرض مدیر عوض شده
