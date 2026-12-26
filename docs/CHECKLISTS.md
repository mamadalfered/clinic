# چک‌لیست‌ها

## الف) فیچر جدید — بک‌اند

- [ ] موجودیت با قواعد دامنه و بدون وابستگی به EF/ASP.NET
- [ ] `IEntityTypeConfiguration`: طول، ایندکس، فیلتر حذف نرم، `RowVersion`
- [ ] قرارداد مخزن در Core، پیاده‌سازی در Infrastructure (بدون `SaveChanges`)
- [ ] DTO + Validator (FluentValidation) + UseCase + ثبت DI
- [ ] بررسی مالکیت/مجوز در UseCase (نه فقط Policy)
- [ ] `[Authorize(Policy = "Perm:...")]` روی کنترلر/اکشن
- [ ] `[EnableRateLimiting("write-strict")]` برای نوشتن
- [ ] `CancellationToken` تا انتهای زنجیره
- [ ] مهاجرت + بازبینی SQL تولیدشده
- [ ] حسابرسی برای عملیات حساس
- [ ] تست دامنه + تست مخزن + (در صورت نیاز) تست یکپارچگی
- [ ] به‌روزرسانی `backend/docs/API-CONTRACT.md`
- [ ] به‌روزرسانی `backend/docs/PERSISTENCE.md` (اگر مدل/مهاجرت عوض شد)
- [ ] ثبت قاعدهٔ تازه در `backend/docs/SKILL.md`/`CODING-RULES.md`

## ب) فیچر جدید — فرانت

- [ ] پوشهٔ فیچر با `services`, `hooks`, `schemas`, `pages`, `components`
- [ ] سرویس فقط از `core/api/http.js` استفاده می‌کند
- [ ] Query Key از `QUERY_KEYS` (بدون رشتهٔ پراکنده)
- [ ] حالت‌های loading / empty / error / success
- [ ] فرم با zod + پیام فارسی + نمایش خطاهای سرور
- [ ] دکمه‌های حساس داخل `<Can permission=...>`
- [ ] مسیر در `AppRouter` + گارد مجوز + آیتم منو
- [ ] RTL و موبایل بررسی شده؛ اعداد/تاریخ فارسی
- [ ] `npm run check` و `npm run build`
- [ ] به‌روزرسانی `front/docs` در صورت الگوی تازه
- [ ] `front/docs/SKILL.md` و `ROUTING-ACCESS.md` برای قاعده/مسیر جدید

## ج) امنیت (هر PR مرتبط)

- [ ] ورودی اعتبارسنجی شده (سرور، نه فقط فرانت)
- [ ] مجوز سرور اعمال شده؛ فرانت فقط UX
- [ ] دادهٔ حساس در URL/لاگ نیست
- [ ] خطا پیام عمومی دارد؛ جزئیات فقط لاگ
- [ ] نرخ درخواست برای مسیر پرهزینه تنظیم شده
- [ ] راز جدید در `.env`/محیط، نه مخزن
- [ ] وابستگی جدید بررسی‌شده (`npm audit`, `dotnet list package --vulnerable`)
- [ ] چک‌لیست [SECURITY-SKILL.md](./skills/SECURITY-SKILL.md) اجرا شده
- [ ] ریسک پذیرفته‌شده جدید در رجیستری امنیت ثبت شده

## د) پیش از انتشار

- [ ] بیلد Release بک‌اند و فرانت سبز
- [ ] تست‌ها و smoke سبز
- [ ] مهاجرت روی کپی DB تولید آزمایش شده (با پشتیبان)
- [ ] `SeedOnStartup=false`، Swagger خاموش، CORS محدود
- [ ] **`ForwardedHeaders:KnownProxies/KnownNetworks` پر شده** اگر سرویس پشت
      Nginx/ARR/ترمینیتور است — بدون آن همهٔ کاربران یک IP می‌شوند و
      `auth-strict` سراسری عمل می‌کند (راهنما: [DEPLOYMENT.md](./DEPLOYMENT.md)).
      نشانه در لاگ شروع: پیام `ForwardedHeaders:KnownProxies/KnownNetworks خالی است`
      که در Production با سطح Error نوشته می‌شود.
- [ ] HTTPS و هدرها بررسی شده
- [ ] پشتیبان‌گیری و مسیر بازگشت (rollback) مشخص
- [ ] پایش ۵۰۰/۴۲۹ و هشدار فعال
- [ ] حساب‌های پیش‌فرض/آزمایشی حذف یا رمز عوض شده
- [ ] مستندات استقرار/API/ریسک به‌روز و `node scripts/check-docs.mjs` سبز

## ه) بازبینی کد (Reviewer)

- [ ] جهت وابستگی لایه‌ها رعایت شده
- [ ] منطق در لایهٔ درست است (نه در کنترلر/کامپوننت)
- [ ] نام‌ها گویا؛ کامنت‌ها «چرا» را می‌گویند
- [ ] خطاها/حالت‌های مرزی پوشش داده شده
- [ ] تست معنادار است، نه تست برای پوشش درصد
- [ ] مستند/چک‌لیست به‌روز شده و در توضیح PR ذکر شده
- [ ] هیچ سند کهنه/متناقض باقی نمانده (`node scripts/check-docs.mjs`)
- [ ] هیچ راز/فایل تولیدی/کد مرده در تغییرات نیست
