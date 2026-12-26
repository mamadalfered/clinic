# شروع به کار

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

## پیش‌نیازها

| ابزار | نسخهٔ دیده‌شده در توسعه | توضیح |
| --- | --- | --- |
| .NET SDK | 8.0.4xx (پروژه net8.0) | SDK 9/10 هم بیلد می‌کند؛ TargetFramework همان 8 است |
| Node.js | 24.x | Vite 8 به Node 20.19+ نیاز دارد |
| npm | 11.x | pnpm/yarn پشتیبانی می‌شوند ولی قفل بستهٔ این قالب npm است |
| SQL Server | 2019+ یا LocalDB | در توسعه می‌توان از LocalDB استفاده کرد |
| dotnet-ef | 8.x | `dotnet tool install --global dotnet-ef --version 8.*` |

## ۱) بک‌اند

```powershell
cd backend

# ۱. کلید JWT و رشتهٔ اتصال (این فایل در git نیست)
Copy-Item .env.example .env
# Jwt__Key را با یک رشتهٔ تصادفی حداقل ۳۲ کاراکتری پر کنید

dotnet restore
dotnet build Clinic.sln
dotnet test Clinic.sln
```

اجرای اولیه (DB می‌سازد، مهاجرت می‌زند و دادهٔ نمونه می‌ریزد):

```powershell
dotnet run --project 4.EndPoints/Clinic.API
# http://127.0.0.1:7000  —  Swagger: /swagger
```

اگر DB از قبل هست و فقط می‌خواهید مهاجرت بزنید:

```powershell
dotnet ef database update `
  --project 3.Infrastructure/Clinic.Infrastructure `
  --startup-project 4.EndPoints/Clinic.API
```

> ⚠️ `Database:MigrateOnStartup` و `SeedOnStartup` فقط در
> `appsettings.Development.json` روشن‌اند. در تولید، مهاجرت باید مرحلهٔ استقرار
> باشد نه راه‌اندازی برنامه (چند نمونه هم‌زمان = قفل/تداخل).

## ۲) فرانت‌اند

```powershell
cd front
Copy-Item .env.example .env.development   # از قبل موجود است
npm install
npm run dev      # http://localhost:5173
npm run build    # بررسی بیلد تولید
```

پروکسی Vite مسیر `/api` را به `VITE_DEV_API_TARGET` (پیش‌فرض
`http://127.0.0.1:7000`) می‌فرستد؛ بنابراین در توسعه نیازی به CORS نیست.

## ۳) حساب نمونه

با `Database:SeedOnStartup=true` در محیط توسعه:

| ایمیل | رمز | نقش |
| --- | --- | --- |
| `admin@example.com` | `Admin@12345` | `admin` (همهٔ مجوزها) |

> ⚠️ این حساب فقط برای توسعه است. در تولید `SeedOnStartup=false` باشد و کاربر
> مدیر را با یک رمز قوی و از مسیر امن بسازید.

## ۴) تأیید سالم‌بودن

```powershell
curl http://127.0.0.1:7000/health
curl http://127.0.0.1:7000/health/live
```

- `/health/live` فقط زنده‌بودن فرآیند را می‌گوید (برای liveness probe).
- `/health` اتصال دیتابیس را بررسی می‌کند (برای readiness probe).

سپس در فرانت: ورود با حساب نمونه → داشبورد → اقلام → ایجاد/ویرایش/حذف.

## ۵) اسکریپت‌های بررسی

| دستور | کار |
| --- | --- |
| `npm run lint` | ESLint |
| `npm run check:boundaries` | مرز فیچرها/لایه‌ها |
| `npm run check:permissions` | هم‌خوانی کلیدهای مجوز با بک‌اند |
| `npm run smoke` | دود-تست مرورگری (نیازمند API و dev server) |

## رفع اشکال‌های رایج

| نشانه | علت | راه‌حل |
| --- | --- | --- |
| `Jwt:Key تنظیم نشده است` | `.env` نیست یا کلید خالی/کوتاه است | `backend/.env` بساز؛ کلید ≥۳۲ کاراکتر |
| `Failed to bind ... 7000` | نمونهٔ دیگری روی پورت است | پورت را عوض کن یا نمونهٔ قبلی را ببند |
| `Cannot open database` | رشتهٔ اتصال/سرویس SQL | `ConnectionStrings__DefaultConnection` و سرویس `MSSQLSERVER` را بررسی کن |
| `dotnet ef` هنگام طراحی خطا می‌دهد | گارد `EF.IsDesignTime` | نباید خطا بدهد؛ اگر داد لاگ کامل را ببین |
| ورود می‌شود ولی بلافاصله خارج می‌شوم | ساعت سیستم/`ClockSkew` یا `Jwt:Key` عوض شده | ساعت را sync کن؛ کلید را ثابت نگه دار |
| ۴۲۹ پیاپی در توسعه | سیاست `auth-strict` (۵ در دقیقه) | یک دقیقه صبر یا مقدار را در appsettings کمتر/بیشتر کن |
| صفحه سفید فرانت | خطای رندر | کنسول مرورگر + `front/.preview` در smoke |

## بعد از راه‌اندازی

1. [CONVENTIONS.md](./CONVENTIONS.md) را بخوان.
2. مستند لایه‌ای که در آن کار می‌کنی را باز کن.
3. برای پروژهٔ واقعی، [NEW-PROJECT.md](./NEW-PROJECT.md) را اجرا کن.
