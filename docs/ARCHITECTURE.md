# معماری پروژه

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

## ۱) هدف و مرزها

این قالب برای «سامانهٔ اداری/داشبوردی با احراز هویت، نقش و مجوز» ساخته شده است:
چند کاربر، دادهٔ رابطه‌ای، عملیات CRUD، گزارش‌های صفحه‌بندی‌شده و نیاز به
قابل‌ردیابی‌بودن خطاها.

**در محدودهٔ قالب:** ساختار لایه‌ها، احراز هویت/مجوز، قرارداد خطا، محدودیت نرخ،
لاگ و حسابرسی، الگوی فیچر در فرانت، تم و RTL.

**خارج از محدوده (عمداً):** پرداخت، پیامک/ایمیل، آپلود فایل، جست‌وجوی متنی
پیشرفته، مولتی‌تننسی، ریزسرویس. هر کدام الگوی مشخصی دارند که باید آگاهانه اضافه
شوند، نه به‌صورت نیمه‌کاره در قالب.

## ۲) نمای کلان

```
┌─────────────────────────────┐        HTTPS/JSON        ┌──────────────────────────────┐
│  React SPA (Vite)           │  ──────────────────────▶ │  ASP.NET Core API (.NET 8)   │
│  app / core / shared /      │  ◀────────────────────── │  4.EndPoints → 2.Application │
│  features                   │   ApiResponse<T>         │        ↓            ↓        │
└─────────────────────────────┘                          │  1.Core     3.Infrastructure │
                                                         └──────────────┬───────────────┘
                                                                        │ EF Core
                                                                        ▼
                                                                  SQL Server
```

- کلاینت SPA است؛ API بدون حالت (stateless) با JWT.
- تنها قرارداد بین دو طرف: `ApiResponse<T>` + کدهای وضعیت HTTP + کلیدهای مجوز.
- هیچ منطق کسب‌وکاری در کنترلر یا کامپوننت نیست.

## ۳) لایه‌های بک‌اند

| پروژه | مسئولیت | مجاز است به | ممنوع |
| --- | --- | --- | --- |
| `1.Core` | موجودیت‌ها، قواعد دامنه، قرارداد مخازن/سرویس‌ها، استثناهای دامنه، کاتالوگ مجوز | — | EF Core، ASP.NET، هر بستهٔ بیرونی اجرایی |
| `2.Application` | UseCaseها، DTO، Validator، Mapper، صفحه‌بندی | Core | EF Core، HttpContext، IConfiguration |
| `3.Infrastructure` | EF Core، مخازن، JWT، BCrypt، لاگ حسابرسی | Core (+ Application فقط برای ثبت DI) | ASP.NET MVC، ارجاع به EndPoints |
| `4.EndPoints` | کنترلر، Middleware، Policy، Rate Limit، Swagger، ترکیب DI | Application, Infrastructure | منطق کسب‌وکار |

**قاعدهٔ وابستگی:** فلش‌ها فقط به سمت داخل (`4 → 2 → 1`). اگر `Core` به EF نیاز
داشت، یعنی مدل دامنه آلوده شده است؛ راه‌حل، قرارداد در Core و پیاده‌سازی در
Infrastructure است.

**جریان یک درخواست نوشتن:**

1. کنترلر بدنه را می‌گیرد و `ICurrentUser`/`CancellationToken` را می‌فرستد.
2. UseCase قاعده را بررسی می‌کند (مالکیت، وضعیت، تکراری‌بودن) و موجودیت می‌سازد.
3. مخزن `Add/Update` می‌کند؛ **هیچ مخزنی `SaveChanges` نمی‌زند**.
4. `IUnitOfWork.SaveChangesAsync` در UseCase صدا زده می‌شود (مرز تراکنش).
5. Middleware استثنا را به `ApiResponse` و کد وضعیت نگاشت می‌کند.

## ۴) لایه‌های فرانت

| پوشه | مسئولیت | قاعده |
| --- | --- | --- |
| `src/app` | پوسته، مسیرها، گاردها، Providerها، ErrorBoundary | تنها لایه‌ای که فیچرها را می‌شناسد |
| `src/core` | HTTP، توکن، store احراز هویت، مجوز، تم، Toast، ابزارها | بدون وابستگی به فیچرها |
| `src/shared` | UI Kit، فرم، hookهای عمومی | بدون وابستگی به فیچرها |
| `src/features/<name>` | API، hook، schema، صفحه، کامپوننت همان قلمرو | فقط از core/shared import می‌کند |

مرزها با `npm run check:boundaries` اجرا می‌شوند؛ مثلاً axios فقط در
`core/api`، و هیچ فیچری فیچر دیگر را import نمی‌کند (استثنا: `dashboard` که
لایهٔ ترکیب است و مستند شده).

## ۵) ساختار پوشه‌ها

```
backend/
├── 1.Core/Clinic.Core/
│   ├── Common/{BaseEntity,Constants,Security}
│   ├── Entities/AuditLog.cs
│   ├── Exceptions/DomainExceptions.cs
│   ├── Interfaces/{Repositories,Services}
│   └── Features/{Auth,Files,Dictionary}/{Entities,Interfaces}
├── 2.Application/Clinic.Application/
│   ├── Common/{DTOs,Helpers,Pagination}
│   └── Features/<Feature>/{DTOs,Validators,UseCases,<Feature>ServiceRegistration}
├── 3.Infrastructure/Clinic.Infrastructure/
│   ├── Persistence/{AppDbContext,Configurations,Migrations,DbInitializer}
│   ├── Common/{Repositories,Services}
│   └── Features/Auth/{Options,Services}
├── 4.EndPoints/Clinic.API/
│   ├── Controllers/
│   ├── Middleware/
│   ├── Authorization/
│   └── Common/
└── Tests/Clinic.Tests/
```

```
front/src/
├── app/{layout,router,guards,providers}
├── core/{api,auth,access,errors,i18n,query,theme,ui,utils}
├── shared/{ui,forms,hooks}
├── features/{auth,dashboard,misc}
└── config/env.js
```

## ۶) دامنهٔ نمونه

از فاز A0، فیچر نمونهٔ `Items` حذف شده است (ADR-016). فیچرهای واقعی الگو:

- `Files` — آپلود/دریافت/حذف با ذخیره‌سازی انتزاعی، مالکیت و سطح دسترسی.
- `Dictionary` — دادهٔ مرجع خواندنی با DTO و UseCaseهای کوچک.
- `Auth` — OTP، تکمیل پروفایل، توکن و تغییر فیلد حساس (A1).
- `Companies` / `Farms` / `Livestock` / `Providers` — دامنهٔ چندموجودیتی با
  سقف‌ها و مالکیت پیچیده (A2).
- `Products` / `Checklists` — محصول با اسناد و استعلام، چک‌لیست با آیتم و
  اجرای تغییرناپذیر (A3).
- `Content` / `Cms` / `Site` — مقاله و دیدگاه، استوری/بنر/ویدئو/دوره،
  صفحهٔ ثابت و تماس، تجمیع خانه و جست‌وجوی سراسری (A4).
- `Jobs` / `Ads` / `Expo` — آگهی شغلی و درخواست/رزومه/نشان‌شده، آگهی کاربران
  با بازبینی، نمایشگاه و درخواست غرفه (A5).
- `Chat` / `Support` / `Billing` — گفت‌وگو و اعلان، تیکت/شکایت/دیدگاه/
  نشان‌کردن و درخواست خدمت/آگهی، پلن/سفارش/فاکتور (A6).
- `Admin` — آمار داشبورد، مدیریت کاربران و نقش، صف‌های بررسی، گزارش سری
  زمانی، حسابرسی، نمای امنیت و تنظیمات غیرحساس (A7).

مسیر کامل `FilesController → UploadFileUseCase → MediaFileRepository →
IFileStorage` همان الگویی است که هر دامنهٔ تازه (محصول، محتوا…) تکرار می‌کند:
Entity با رفتار دامنه → Config → Repository → UseCase → DTO → Validator →
Controller نازک → تست.

## ۷) نقاط توسعه

- **فیچر جدید بک‌اند:** `backend/docs/TEMPLATES.md`
- **فیچر جدید فرانت:** `front/docs/TEMPLATES.md`
- **پروژهٔ تازه:** `docs/NEW-PROJECT.md`
- **تغییر مدل داده:** `backend/docs/PERSISTENCE.md` (مهاجرت، بک‌فیل، حذف نرم)

## ۸) تصمیم‌های کلیدی

خلاصه در [DECISIONS.md](./DECISIONS.md). مهم‌ترین‌ها: JWT بدون حالت + Refresh
چرخشی، مجوز کلیدمحور (نه نقش‌محور)، قرارداد خطای یکسان، صفحه‌بندی سمت سرور،
حذف نرم با فیلتر سراسری، و مرز صریح فیچرها در فرانت.
