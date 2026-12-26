# آزمون

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

## ۱) هرم آزمون این قالب

| سطح | ابزار | چه چیزی | سرعت |
| --- | --- | --- | --- |
| دامنه | xUnit | قواعد `MediaFile`/`CategoryKinds`، صفحه‌بندی، کاتالوگ مجوز | میلی‌ثانیه |
| مخزن/نگاشت | xUnit + EF InMemory | فیلترها، مالکیت، حذف نرم، صفحه‌بندی | ثانیه |
| یکپارچگی API | `WebApplicationFactory<Program>` + EF InMemory | ماتریس نقش×Endpoint، مالکیت (IDOR)، نرخ/هدر پروکسی، قرارداد پاسخ | ده‌ها ثانیه |
| کارایی | SQL Server LocalDB + `DbCommandInterceptor` | سقف SELECTهای داشبورد (گارد N+1) | ثانیه |
| UI | Playwright (`smoke`، `auth:flow`، `roles:matrix`) | ورود، ریدایرکت پنل نقش، مرز پنل‌ها، ناوبری | ~۱ دقیقه |
| ایستا | ESLint، مرزها، کاتالوگ مجوز/نقش، بودجهٔ باندل | خطای ساختاری/امنیتی/کارایی | میلی‌ثانیه

## ۲) اجرا

```powershell
cd backend
dotnet test Clinic.sln

cd ../front
npm run lint
npm run check:boundaries
npm run check:permissions
npm run build          # postbuild: بودجهٔ باندل (check:bundle)
npm run smoke          # نیازمند npm run dev (فاز UI: بدون API هم سبز است)
npm run audit          # ۱۱۴ مسیر: دارایی ۴۰۴/خطای کنسول (نیازمند dev server)
npm run auth:flow      # جریان واقعی OTP (نیازمند dev + API)
npm run roles:matrix   # ماتریس ۸ نقش در مرورگر (نیازمند dev + API)
npm run parity         # عکس اپ و پروتوتایپ برای مقایسهٔ ظاهر (۱۴۴۰px؛ PARITY_WIDTH برای ۳۹۰px)
```

## ۳) بک‌اند

- **۲۰۹ تست** در `Tests/Clinic.Tests`؛ جزئیات هارنس و فهرست فایل‌ها در
  [`backend/docs/TESTING.md`](../backend/docs/TESTING.md).
- دو لایهٔ یکپارچگی:
  - `WebApplicationFactory<Program>` + EF InMemory برای ماتریس نقش×Endpoint
    (۲۰۰+ Endpoint × ۱۰ نقش)، مالکیت (IDOR) و نرخ/هدر پروکسی.
  - SQL Server LocalDB برای شمارش SELECT داشبورد؛ اگر LocalDB نصب نباشد همان
    یک تست Skip می‌شود، نه Fail.
- **InMemory** جای SQL Server را نمی‌گیرد: `LIKE`، collation، `rowversion` و
  تراکنش واقعی تفاوت دارند. برای منطق مخزن خوب است؛ برای رفتار SQL، تست
  LocalDB/Testcontainers لازم است.
- الگوی نام‌گذاری: `Method_Condition_ExpectedResult`.
- تست باید مستقل و بدون ترتیب باشد؛ دیتابیس InMemory با نام یکتا در هر تست.
- برای هر استثنای دامنه، حداقل یک تست «باید خطا بدهد» بنویس.
- تست یکپارچگی از توکن واقعی (HS256 با همان کلید/Issuer/Audience) استفاده
  می‌کند تا `OnChallenge`/`OnForbidden`، شکل `ApiResponse` و CorrelationId
  هم آزموده شوند.

> ⚠️ `Program` با `public partial class Program;` برای همین کار exposes شده است.

## ۴) فرانت

- ESLint: خطاها باید صفر باشند؛ warning جدید هم در PR توضیح داده شود.
- `check:boundaries`: قواعد معماری (axios فقط core/api، مرز فیچرها،
  localStorage فقط storage).
- `check:permissions`: هم‌خوانی کلیدهای مجوز با `PermissionKeys.cs`، نقش‌ها با
  `Roles.cs`/`ROLE_KEYS` و برچسب‌های `roles.*` در `fa`/`en`.
- `smoke`: با Chrome نصب‌شده اجرا می‌شود (`playwright-core` + channel chrome)،
  اسکرین‌شات‌ها در `front/.preview/`.
- `auth:flow`: یک ورود واقعی OTP؛ `roles:matrix`: هشت نقش (ورود، خانهٔ نقش،
  سایدبار، مرز پنل‌ها). هر دو به dev server + API با Seed نیاز دارند.
- `audit` و `parity` هم با همان Chrome اجرا می‌شوند و به dev server زنده نیاز
  دارند. `audit` باید برای هر ۱۱۴ مسیر صفر خطا بدهد (نه فقط سیاههٔ کامپایل).
- `npm run build` به‌صورت `postbuild` بودجهٔ باندل را اجرا می‌کند:
  JS/CSS اولیه و کل (gzip)، بزرگ‌ترین چانک و فونت آیکون. بودجه در
  `front/scripts/check-bundle-budget.mjs` است؛ عبور فقط با دلیل مستند مجاز است.
- جزئیات روش تطابق ظاهر، اختلاف‌های آگاهانه و اعداد اندازه‌گیری:
  [`front/docs/TESTING.md`](../front/docs/TESTING.md) §۳.
- تست واحد کامپوننت در قالب نیست؛ وقتی فرم/منطق پیچیده اضافه شد Vitest +
  Testing Library را اضافه کن (وابستگی جدید = ADR).

## ۵) CI پیشنهادی (GitHub Actions)

```yaml
jobs:
  backend:
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: '8.0.x' }
      - run: dotnet test backend/Clinic.sln --configuration Release

  frontend:
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-node@v4
        with: { node-version: '24', cache: 'npm', cache-dependency-path: front/package-lock.json }
      - run: npm ci
        working-directory: front
      - run: npm run check
        working-directory: front
      - run: npm run build
        working-directory: front
      - run: node scripts/check-docs.mjs
```

- smoke را در CI فقط با سرویس‌های بالا آمده (docker compose) اجرا کن.
- مهاجرت را در CI اجرا نکن؛ مرحلهٔ استقرار جدا باشد.

## ۶) بررسی مستندات

```powershell
node scripts/check-docs.mjs
```

- وجود مستندات ضروری، همهٔ لینک‌های نسبی و ایندکس‌ها را بررسی می‌کند.
- لینک شکسته یا سند گم‌شده → خروج ۱ (CI باید fail شود).
- این بررسی جای بازبینی انسانی «آیا تغییر در سند درست ثبت شد؟» را نمی‌گیرد؛
  جدول «تغییر → سند» در [DOCUMENTATION.md](./DOCUMENTATION.md) مرجع است.

## ۷) چه چیزی را تست نکنیم

- getter/setter ساده، DTO بدون منطق، کتابخانه‌های بیرونی.
- پیاده‌سازی داخلی (private) — رفتار عمومی را تست کن.
- تست‌های شکنندهٔ وابسته به زمان/شبکه؛ زمان را تزریق کن (`DateTime` پارامتر
  است، همان‌طور که در `MediaFile.Create` هست).
