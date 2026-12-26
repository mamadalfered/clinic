# ساخت پروژهٔ تازه از این قالب

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

## ۱) روش خودکار (پیشنهادی)

```powershell
# از ریشهٔ مخزن
./scripts/new-project.ps1 -Name Warehouse -Destination K:\Projects\Warehouse
```

کارهای اسکریپت:

1. کپی همهٔ فایل‌ها به‌جز `bin/`, `obj/`, `node_modules/`, `dist/`,
   `.git/`, `.preview/`, فایل‌های `.env` واقعی.
2. تغییر نام فایل‌ها و پوشه‌ها: `Clinic.*` → `<Name>.*`.
3. جایگزینی هوشمند متن `Clinic` → `<Name>` و `clinic` → `<name>` در کد،
   پروژه‌ها، `sln`، `package.json`، کلیدهای localStorage و مستندات.
   واژه‌های عمومی مثل `outputTemplate` (Serilog)، `MessageTemplate` و
   `grid-template-columns` دست‌نخورده می‌مانند.
4. تغییر نام اسکریپت‌های `.ps1` با BOM ذخیره می‌شود تا Windows PowerShell 5.1
   متن فارسی را درست بخواند.
5. بررسی نهایی: اگر نامی از قالب باقی مانده باشد، هشدار می‌دهد.
6. چاپ مراحل بعدی (ساخت `.env`، مهاجرت، نصب فرانت).

پارامترها:

| پارامتر | پیش‌فرض | توضیح |
| --- | --- | --- |
| `-Name` | اجباری | PascalCase و فقط حروف/ارقام انگلیسی |
| `-Destination` | `..\<Name>` | پوشهٔ مقصد (نباید از قبل محتوا داشته باشد مگر `-Force`) |
| `-Force` | خاموش | اجازهٔ نوشتن در پوشهٔ موجود |
| `-InitGit` | خاموش | `git init` و کامیت اول |

> ⚠️ اسکریپت هیچ فایل خارج از `-Destination` را تغییر نمی‌دهد. مسیر را قبل
> از اجرا بررسی کن.

## ۲) روش دستی / چک‌لیست تغییر نام

- [ ] نام Solution: `Clinic.sln` → `<Name>.sln`
- [ ] نام پروژه‌ها: `Clinic.Core`, `Clinic.Application`,
      `Clinic.Infrastructure`, `Clinic.API`, `Clinic.Tests`
- [ ] Namespaceها و `using`ها
- [ ] `Directory.Build.props` (نام/نسخه در صورت وجود)
- [ ] رشتهٔ اتصال و نام DB (`ClinicDb` → `<Name>Db`)، مهاجرت اولیه را
      بازتولید کن (DB خالی)
- [ ] `Jwt:Issuer` / `Jwt:Audience`
- [ ] `package.json` (`name`) و کلیدهای `clinic.*` در `STORAGE_KEYS`
- [ ] عنوان و favicon فرانت (`index.html`, `env.appName`)
- [ ] `Seed:AdminEmail` و رمز پیش‌فرض
- [ ] متن‌های برند در `LoginPage` و `AppShell`
- [ ] مستندات: نام قالب در README/AGENTS/ARCHITECTURE

## ۳) جایگزینی دامنهٔ نمونه

فیچرهای `Files` و `Dictionary` الگوی کامل‌اند، نه بخشی از زیرساخت. برای دامنهٔ واقعی:

1. موجودیت را در `1.Core/Features/<Domain>/Entities` بساز (قواعد در خود
   موجودیت، مثل `MediaFile.Create`).
2. `I<Domain>Repository` را در Core و پیاده‌سازی را در Infrastructure بساز.
3. `DbSet` + `IEntityTypeConfiguration` را اضافه کن (ایندکس‌ها، طول‌ها،
   فیلتر حذف نرم، `RowVersion`).
4. DTO/Validator/UseCase/Registration را در Application اضافه کن.
5. کنترلر نازک با Policy مجوز.
6. مهاجرت: `dotnet ef migrations add Add<Domain>`.
7. تست دامنه + مخزن.
8. فیچر فرانت: `services`, `hooks`, `schemas`, `pages`, `components`؛ سپس
   مسیر و آیتم منو.
9. فیچرهای نمونه‌ای را که لازم نداری حذف کن (فرانت و بک‌اند) تا کد مرده نماند.

## ۴) کارهای پس از تولید

- [ ] `backend/.env` با کلید JWT تصادفی
- [ ] `front/.env.development` (در صورت نیاز آدرس API)
- [ ] `dotnet ef database update` روی DB تازه
- [ ] `npm install` و `npm run build`
- [ ] اجرای `npm run smoke` پس از بالا آمدن هر دو سرویس
- [ ] تغییر حساب مدیر پیش‌فرض و خاموش‌کردن Seed در تولید
- [ ] افزودن نخستین ADR برای تصمیم‌های دامنه
- [ ] تنظیم CI و محیط استقرار (HTTPS، CORS، لاگ متمرکز)

## ۵) چه چیزی را نگه دار

- ساختار لایه‌ها و مرزهای فرانت
- قرارداد `ApiResponse` و نگاشت خطا
- مدل مجوز کلیدمحور و اسکریپت هم‌خوانی
- سیاست‌های نرخ و هدرهای امنیتی
- الگوی تست و چک‌لیست‌ها

> ⚠️ اگر بخشی از زیرساخت را «موقتاً» حذف می‌کنی، دلیل و تاریخ را در
> `docs/DECISIONS.md` ثبت کن؛ در غیر این صورت نسل بعدی نمی‌داند عمدی بوده یا
> فراموش‌شده.
