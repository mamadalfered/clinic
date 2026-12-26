# سامانهٔ جامع مدیریت کلینیک

وب‌اپ کامل مدیریت کلینیک چندتخصصی با دو بخش کاری:

- **بخش داخلی (کارکنان):** مدیریت پزشکان و پرسنل، نقش و دسترسی، پروندهٔ بیمار،
  نوبت‌دهی، پذیرش، صف، نسخه، صندوق و گزارش.
- **بخش عمومی (بیمار):** ورود با موبایل + کد یک‌بارمصرف، دیدن پزشکان و خدمات،
  نوبت‌های آزاد، رزرو آنلاین و پرداخت.

معماری: **.NET 8 Clean Architecture** + **React 19 / Vite / Tailwind 4** +
**SQL Server**. این مخزن روی چهارچوب تیم ساخته شده و دامنهٔ آن از یک نمونهٔ
نمایشی (دام و طیور) به دامنهٔ کلینیک تبدیل شده است. سند برنامهٔ محصول و نقشهٔ
راه: [`docs/clinic-app-plan.md`](docs/clinic-app-plan.md).

> این مخزن یک محصول در حال توسعه است، نه قالب نمایشی. قواعد نگه‌داری در
> [`AGENTS.md`](AGENTS.md) و حالت کار عامل در [`docs/SKILL.md`](docs/SKILL.md) است.

## وضعیت فعلی (اسکلت + اولین برش عمودی)

**زیرساخت آماده از چهارچوب:**
- بک‌اند چهارلایه با مرز اجباری `4.EndPoints → 2.Application → 1.Core` و
  `3.Infrastructure → 1.Core`.
- احراز هویت: JWT کوتاه‌عمر + Refresh Token چرخشی با تشخیص استفادهٔ مجدد،
  bcrypt، ورود با موبایل + OTP (۶ رقمی).
- مجوز کلیدمحور (`PermissionKeys.cs` + آینهٔ فرانت)، قرارداد یکسان
  `ApiResponse<T>`، محدودیت نرخ، Serilog، `AuditLog`، حذف نرم، `RowVersion`.
- فرانت: React Query + axios با تمدید single-flight، فرم‌های zod، گاردهای مسیر،
  UI Kit با تم روشن/تاریک، RTL و تاریخ شمسی با `Intl`.
- چندزبانگی fa/en با `i18next`.
- استقرار: Docker Compose + Nginx و مسیر IIS.

**دامنهٔ ساخته‌شده (برش‌های عمودی):**
- **پذیرش/رزرو:** `Patient`, `Doctor`, `ClinicService`, `DoctorSchedule`,
  `ClinicAppointment` + موتور **اسلات آزاد** از برنامهٔ حضور (منطقهٔ زمانی
  کلینیک)، **رزرو آنلاین** با hold/`pendingPayment`، سرویس زمان‌بندی‌شدهٔ
  آزادسازی نوبت‌های منقضی، و قید یکتای اسلات.
- **صف پذیرش:** `QueueTicket`/`QueueEvent` با ماشین‌وضعیت و auto-defer، برد
  **نمایشگر سالن** (بدون دادهٔ شخصی) و polling.
- **پروندهٔ بالینی:** `Encounter` (علائم حیاتی/تشخیص/طرح/پیگیری) و
  `Prescription` (+ اقلام دارو) با API و پنل بیمار.
- **نقش‌ها:** `admin`, `manager`, `doctor`, `nurse`, `receptionist`, `cashier`,
  `accountant`, `user` با بستهٔ مجوز و آینهٔ فرانت.
- **پنل بیمار:** `/book` (تقویم شمسی)، `/board`، `/me` (نوبت‌های من، لینک
  `Patient↔User`).
- کنترلرها: `Auth`, `Care`, `Files`, `SiteConfig`, `PublicCare`, `Queue`, `Me`.

**باقی‌مانده (فازهای بعد، مطابق `docs/clinic-app-plan.md` §۱۴):**
1. درگاه پرداخت واقعی (زرین‌پال) + تأیید بیعانه (فعلی: Mock).
2. پیامک واقعی (`ISmsSender`؛ فعلی: Noop).
3. گزارش‌ها و داشبورد مدیریتی.
4. ماژول‌های تخصصی (دندان، بارداری، سونوگرافی) و مجوزهای ریزتر.

## شروع سریع

```powershell
# بک‌اند
cd backend
Copy-Item .env.example .env      # Jwt__Key را پر کن (≥۳۲ کاراکتر)
dotnet run --project 4.EndPoints/Clinic.API     # http://127.0.0.1:7000

# فرانت (ترمینال دوم)
cd front
npm install
npm run dev                       # http://localhost:5173
```

راهنمای کامل: [`docs/GETTING-STARTED.md`](docs/GETTING-STARTED.md)

## ساختار

```
docs/                 قواعد سطح پروژه (معماری، امنیت، خطا، نرخ، آزمون، ADR)
backend/
  docs/               قواعد بک‌اند + قرارداد API + راهنمای مهاجرت
  1.Core/             دامنه، قراردادها، مجوزها (بدون EF/ASP.NET)
  2.Application/      UseCase، DTO، Validator
  3.Infrastructure/   EF Core، JWT، bcrypt، حسابرسی
  4.EndPoints/        API، Middleware، Policy، Rate Limit
  Tests/              xUnit
front/
  docs/               قواعد فرانت
  src/app/            پوسته، مسیر، گارد، Provider
  src/core/           HTTP، نشست، دسترسی، تم، i18n، خطا
  src/shared/         UI Kit، فرم، hook
  src/features/       فیچرهای کسب‌وکار (auth، care، ...)
deploy/               Docker Compose، Nginx، Dockerfile، اسکریپت IIS
scripts/              ابزار ساختار، بررسی مستندات و مولد پروژه
```

## کیفیت و آزمون

```powershell
cd backend; dotnet build Clinic.sln; dotnet test Clinic.sln
cd front;   npm run check && npm run build
node scripts/check-docs.mjs               # لینک‌ها و مستندات ضروری
node scripts/check-backend-structure.mjs  # چیدمان فیچر/کنترلر بک‌اند
```

دستورهای کامل و معیار هر تغییر: [`docs/TESTING.md`](docs/TESTING.md) و
[`AGENTS.md`](AGENTS.md) §۱.

## مستندات

| سند | برای چه کسی |
| --- | --- |
| [docs/clinic-app-plan.md](docs/clinic-app-plan.md) | همه — برنامهٔ محصول و نقشهٔ راه کلینیک |
| [AGENTS.md](AGENTS.md) | عامل هوش مصنوعی — قواعد سخت و دستورهای تأیید |
| [docs/SKILL.md](docs/SKILL.md) | عامل هوش مصنوعی / ادامه‌دهندهٔ کار |
| [docs/PROJECT-DOCUMENT.md](docs/PROJECT-DOCUMENT.md) | همه — وضعیت جاری پروژه |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | همه — تصویر کلان و مرزها |
| [docs/CONVENTIONS.md](docs/CONVENTIONS.md) | همه — قواعد کد و بازبینی |
| [docs/SECURITY.md](docs/SECURITY.md) | امنیت و استقرار |
| [docs/ERROR-HANDLING.md](docs/ERROR-HANDLING.md) | قرارداد خطا در دو لایه |
| [docs/RATE-LIMITING.md](docs/RATE-LIMITING.md) | تنظیم سقف درخواست |
| [docs/TESTING.md](docs/TESTING.md) | تست و CI |
| [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) | استقرار (Docker و IIS) |
| [docs/DECISIONS.md](docs/DECISIONS.md) | تصمیم‌های معماری (ADR) |
| [backend/docs](backend/docs/README.md) | توسعه‌دهندهٔ بک‌اند |
| [front/docs](front/docs/README.md) | توسعه‌دهندهٔ فرانت |

## یادداشت‌های محیط

- پورت پیش‌فرض بک‌اند ۷۰۰۰ و فرانت ۵۱۷۳؛ اگر اشغال بود
  `$env:ASPNETCORE_URLS='http://127.0.0.1:7100'`.
- `backend/.env` و `front/.env.local` محلی‌اند و کامیت نمی‌شوند.

مجوز: پیش از انتشار عمومی، مجوز پروژه را مشخص کنید.
# clinic
