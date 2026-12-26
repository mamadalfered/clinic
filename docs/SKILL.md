---
name: clinic-project
description: Operational skill for the whole Clinic repository (ASP.NET Core 8 Clean Architecture backend + React 19/Vite frontend). Covers the source-of-truth hierarchy, non-negotiable architecture/security/contract rules, the mandatory documentation-update protocol, feature recipes, verification commands and known traps. Use before extending, reviewing, fixing or documenting any part of the project.
whenToUse: The user asks to add/change a feature, review compliance, fix a bug, change the API contract, add a permission/rate policy/migration, update the UI, generate a new project from the clinic, or record a decision. Also use when a task starts with "continue", "complete", "audit", "check" or "document".
---

# SKILL — قالب زیرساختی پروژه

**این فایل را قبل از تغییر خواندن کامل بخوان.** راهنمای عملیاتی agent است، نه
مرجع کامل. مرجع هر لایه:

- بک‌اند: [`../backend/docs/SKILL.md`](../backend/docs/SKILL.md)
- فرانت: [`../front/docs/SKILL.md`](../front/docs/SKILL.md)
- امنیت: [`skills/SECURITY-SKILL.md`](skills/SECURITY-SKILL.md)
- ثبت تغییرات: [`DOCUMENTATION.md`](DOCUMENTATION.md)

## ۰) اول حالت کار را انتخاب کن

| حالت | نشانه | کاری که می‌کنی |
| --- | --- | --- |
| **Continue** | «ادامه بده / کامل کن» | کار ناتمام را از مستند/کد پیدا کن، طبق دستور پخت پیش برو |
| **Extend** | «فیچر X را اضافه کن» | Core → Application → Infrastructure → API؛ سپس فرانت |
| **Audit** | «بررسی کن / مطابق قواعد است؟» | چک‌لیست‌ها را اجرا کن، نقض را با `file:line` گزارش بده |
| **Fix** | باگ/آسیب‌پذیری | بازتولید → رفع در منبع حقیقت → تست → مستند → تأیید |
| **Verify** | «سبز است؟» | فقط دستورهای بخش ۵؛ بدون خروجی واقعی «سبز» نگو |
| **Document** | «ثبت کن / مستند کن» | طبق [`DOCUMENTATION.md`](DOCUMENTATION.md) |

## ۱) سلسله‌مراتب حقیقت

```
کد اجراشده + تست‌ها
   ▲
   │ اگر تعارض داشت، کد فعلی است؛ ولی یا کد را اصلاح کن یا ADR بنویس
مستندات لایه (backend/docs, front/docs)
   ▲
مستندات مشترک (docs/)
   ▲
ADRها (docs/DECISIONS.md)
   ▲
پرامپت، چت، حدس، فایل‌های دانش قدیمی
```

قواعد:

1. **هیچ ساختار/فیلد/Endpoint صرفاً به‌خاطر یک متن یا پرامپت ساخته نمی‌شود.**
   اگر پیشنهاد بهتر است: اول ADR → بعد `SKILL.md`/الگوها → بعد کد.
2. اگر سند با کد نمی‌خواند، **در همان تغییر** سند را اصلاح کن؛ سند کهنه را
   رها نکن.
3. اگر کد با قاعدهٔ مستند نمی‌خواند، یا کد را اصلاح کن یا قاعده را با ADR
   عوض کن؛ سکوت ممنوع.

## ۲) دوازده قاعدهٔ غیرقابل‌نقض

| # | قاعده |
| --- | --- |
| ۱ | جهت وابستگی: `EndPoints → Application → Core` و `Infrastructure → Core`. Core/Application بدون EF/ASP.NET. |
| ۲ | `SaveChanges` فقط در `IUnitOfWork` از UseCase؛ مخزن و کنترلر هرگز. |
| ۳ | هر قاعدهٔ اعتبارسنجی **یک مالک** دارد: شکل ورودی FluentValidation، قاعدهٔ وابسته به داده/وضعیت UseCase/دامنه. تکرار = پیام تکراری. |
| ۴ | مجوز **دو لایه** است: Policy برای «چه کاری» + بررسی مالکیت/داده در UseCase برای «کدام ردیف». |
| ۵ | پاسخ‌ها فقط با `ApiResponse<T>`؛ نگاشت استثنا در `GlobalExceptionMiddleware`؛ متن خام استثنا به کاربر نمی‌رود. |
| ۶ | تاریخ در API **ISO-8601 UTC**؛ نمایش شمسی فقط در فرانت با `Intl`. هیچ UseCase تاریخ را شمسی فرمت نمی‌کند. |
| ۷ | کلید مجوز فقط از `PermissionKeys`؛ آینهٔ فرانت `core/access/permissions.js`؛ `npm run check:permissions` باید سبز باشد. |
| ۸ | هر Endpoint پرهزینه/حساس سیاست نرخ دارد؛ ترتیب Pipeline را عوض نکن. |
| ۹ | راز فقط در `.env`/محیط؛ `VITE_*` هرگز راز نیست؛ `.env` کامیت نمی‌شود. |
| ۱۰ | فایل‌ها UTF-8؛ متن فارسی با «ی/ک» فارسی؛ Mojibake یعنی خرابی، نه cosmetic. |
| ۱۱ | هر تغییر امنیتی/معماری ADR + تست/تأیید مستند دارد. |
| ۱۲ | **هیچ تغییری بدون ثبت در مستندات «تمام» نیست** (بخش ۳). |

## ۳) پروتکل اجباری مستندسازی

> **قاعدهٔ طلایی:** هر تغییر رفتاری، قراردادی، ساختاری یا امنیتی باید در همان
> PR در مستند مربوطه ثبت شود. کامیت کد بدون مستند = کار ناتمام.

| تغییر | حداقل مستندهایی که باید به‌روز شوند |
| --- | --- |
| Endpoint/فیلد DTO/کد وضعیت | `backend/docs/API-CONTRACT.md` + `front/docs/API-LAYER.md` (در صورت اثر) + `docs/ERROR-HANDLING.md` برای شکل خطا |
| مجوز جدید | `PermissionKeys.cs` + `permissions.js` + `docs/SECURITY.md` + جدول مجوز در `backend/docs/SECURITY.md` |
| سیاست نرخ | `docs/RATE-LIMITING.md` + `backend/docs/RATE-LIMITING.md` + `appsettings` |
| موجودیت/مهاجرت/ایندکس | `backend/docs/PERSISTENCE.md` + `API-CONTRACT.md` + ADR اگر انتخاب برگشت‌ناپذیر است |
| قاعدهٔ دامنه | `backend/docs/CODING-RULES.md`/`TEMPLATES.md` + تست + در صورت قرارداد، API |
| الگوی UI/کامپوننت | `front/docs/UI-KIT.md` + `front/docs/TEMPLATES.md` |
| مسیر/گارد جدید | `front/docs/ROUTING-ACCESS.md` + `front/docs/SKILL.md` در صورت قاعدهٔ تازه |
| تصمیم معماری | ADR جدید در `docs/DECISIONS.md` + `ARCHITECTURE.md` + `SKILL.md` هر دو لایه |
| امنیت/ریسک پذیرفته‌شده | `docs/SECURITY.md` + `docs/skills/SECURITY-SKILL.md` (رجیستری ریسک) + ADR |
| اسکریپت/ابزار/استقرار | `docs/GETTING-STARTED.md`، `docs/NEW-PROJECT.md` یا `docs/DEPLOYMENT.md` |
| قاعدهٔ کلی جدید | `docs/CONVENTIONS.md` + SKILL لایهٔ مربوطه |
| رفع باگ | مستند مربوطه + تست رگرسیون؛ اگر رفتار عوض شد، قرارداد |

جزئیات، سبک نوشتن و چک‌لیست: [`DOCUMENTATION.md`](DOCUMENTATION.md).

## ۴) دستور پخت — کدام فایل؟

| می‌خواهم… | برو به |
| --- | --- |
| فیچر کامل بک‌اند | `backend/docs/TEMPLATES.md` + `backend/docs/SKILL.md` |
| فیچر کامل فرانت | `front/docs/TEMPLATES.md` + `front/docs/SKILL.md` |
| Endpoint جدید | `backend/docs/SKILL.md` §«Endpoint و مجوز» |
| مهاجرت/موجودیت | `backend/docs/PERSISTENCE.md` |
| تست | `backend/docs/TESTING.md` / `front/docs/TESTING.md` |
| استقرار | `docs/DEPLOYMENT.md` |
| پروژهٔ تازه | `docs/NEW-PROJECT.md` + `scripts/new-project.ps1` |

## ۵) تأیید — بدون خروجی واقعی ادعا نکن

```powershell
# بک‌اند
cd backend
dotnet build Clinic.sln --nologo
dotnet test Clinic.sln --nologo

# فرانت
cd front
npm run check
npm run build

# دود-تست (نیازمند API و dev server)
npm run smoke

# مستندات
cd ..
node scripts/check-docs.mjs
```

| تغییر | حداقل تأیید |
| --- | --- |
| بک‌اند | build + test + مسیرهای خطا (۴۰۰/۴۰۱/۴۰۳/۴۰۴/۴۰۹/۴۲۹) |
| فرانت | `npm run check` + build + بررسی چشمی RTL/تم |
| قرارداد | هر دو طرف + به‌روزرسانی API-CONTRACT |
| امنیت | چک‌لیست `SECURITY-SKILL.md` + تست/اثبات |
| مستندات | `node scripts/check-docs.mjs` |

## ۶) تله‌های شناخته‌شده

- **پورت ۷۰۰۰** ممکن است توسط نمونهٔ دیگری اشغال باشد؛ برای تست
  `$env:ASPNETCORE_URLS='http://127.0.0.1:7100'`.
- **`dotnet ef`** با `EF.IsDesignTime` گارد شده؛ خطای JWT در زمان طراحی
  طبیعی نیست.
- **مخزن بدون `SaveChanges`**؛ اگر در مخزن دیدی، باگ است.
- **GetById + مالکیت**: خواندن تک‌رکورد هم باید مالکیت را بررسی کند (IDOR).
- **`outputTemplate`/`MessageTemplate`** را با جایگزینی کور «clinic» خراب
  نکن؛ مولد پروژه این کلمات را حفظ می‌کند.
- **PowerShell 5.1** فایل `.ps1` بدون BOM را ANSI می‌خواند → متن فارسی خراب
  و اسکریپت parse نمی‌شود.
- **Tailwind v4** فایل‌های Markdown را هم اسکن می‌کند؛ `@source not` برای
  `docs`ها در `index.css` هست — پوشهٔ مستند جدید اضافه کردی، آن را هم اضافه کن.
- **رنگ خام** در کامپوننت ممنوع؛ فقط توکن.
- **`localStorage`** فقط از `core/storage.js`؛ توکن دستی نخوان.
- **Refresh دستی** چرخش توکن را می‌شکند؛ تمدید single-flight در `http.js`.

## ۷) قالب گزارش پایان کار

```text
خلاصه: چه چیزی عوض شد و چرا
تغییرات: فایل‌های کلیدی
تأیید: دستورها + خروجی واقعی
مستندات: کدام فایل‌ها به‌روز شدند
ریسک/باقی‌مانده: اگر هست، با برنامه
```

هیچ‌وقت «تست شد» را بدون خروجی نگو؛ هیچ‌وقت ریسک پذیرفته‌شده را «رفع شد»
نگو.
