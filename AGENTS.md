# AGENTS.md — راهنمای عامل‌های هوش مصنوعی

این فایل برای هر عامل کدنویسی (AI) است که در این مخزن کار می‌کند. هدف: تغییرات
سازگار با قواعد، بدون شکستن مرزها یا تضعیف امنیت.

## ۱) پیش از هر تغییر

1. [`docs/SKILL.md`](docs/SKILL.md) — حالت کار، سلسله‌مراتب حقیقت، پروتکل مستندسازی.
2. سند لایه: [`backend/docs/SKILL.md`](backend/docs/SKILL.md) یا
   [`front/docs/SKILL.md`](front/docs/SKILL.md).
3. برای کار امنیتی: [`docs/skills/SECURITY-SKILL.md`](docs/skills/SECURITY-SKILL.md).
4. اگر تغییر قرارداد مشترک است (خطا، کد وضعیت، هدر، مجوز، نرخ):
   [`docs/ERROR-HANDLING.md`](docs/ERROR-HANDLING.md)،
   [`docs/SECURITY.md`](docs/SECURITY.md)،
   [`docs/RATE-LIMITING.md`](docs/RATE-LIMITING.md).
5. اگر متن کاربری، برچسب، پیام خطا یا زبان جدید اضافه می‌شود:
   [`front/docs/I18N.md`](front/docs/I18N.md) — قاعدهٔ کلیدها، چک‌لیست مهاجرت و
   نقطهٔ ادامه برای ابزار بعدی.
6. دستورهای تأیید:

```powershell
cd backend; dotnet build Clinic.sln; dotnet test Clinic.sln
node scripts/check-backend-structure.mjs  # چیدمان فیچر/کنترلر بک‌اند
cd front;   npm run check; npm run build
cd front;   npm run smoke                 # نیازمند dev server (فاز UI بدون API هم سبز)
cd front;   npm run audit                 # همهٔ مسیرها: دارایی ۴۰۴/خطای کنسول (نیازمند dev server)
cd front;   npm run e2e:api               # قرارداد API زنده (نیازمند اجرای API)
node scripts/check-docs.mjs               # لینک‌ها و مستندات ضروری
```

## ۲) قواعد سخت (نقض نکن)

- جهت وابستگی: `4.EndPoints → 2.Application → 1.Core`؛
  `3.Infrastructure → 1.Core`. Core/Application بدون EF Core و ASP.NET.
- `SaveChanges` فقط در `IUnitOfWork` از UseCase. مخزن هرگز ذخیره نمی‌کند.
- کنترلر بدون منطق کسب‌وکار؛ کامپوننت بدون axios/`localStorage`.
- هر Endpoint محافظت‌شده Policy دارد **و** مالکیت در UseCase بررسی می‌شود.
- کلید مجوز جدید باید هم‌زمان در `PermissionKeys.cs` و
  `front/src/core/access/permissions.js` اضافه شود.
- قرارداد `ApiResponse` و نگاشت استثناها را عوض نکن، مگر با به‌روزرسانی
  مستند و هر دو لایه.
- راز/توکن/رمز در کد، مستند یا `VITE_*` نگذار.
- نرخ/هدر امنیتی/Swagger/Seed را بدون دلیل و ADR تضعیف نکن.
- رنگ خام در کامپوننت نگذار؛ از توکن‌های `index.css` استفاده کن.
- فیچرها فیچر دیگر را import نمی‌کنند (استثنا: `dashboard`).
- متن کاربری جدید hardcoded ننویس؛ کلید در `front/src/core/i18n/locales/<lang>/`
  (فارسی و انگلیسی هم‌زمان) و `useTranslation`. محتوای کاربر (آگهی، خبر، چت،
  نام) ترجمه نمی‌شود. `dir` فقط از `languages.json` روی `<html>`.
- `npm run check:i18n` باید سبز باشد و چک‌لیست `front/docs/I18N.md` §۸ بعد از
  هر موج مهاجرت به‌روز شود.
- فایل `.ps1` را بدون BOM ننویس (PowerShell 5.1 فارسی را خراب می‌کند).

## ۳) مستندسازی هر تغییر (اجباری)

> **قاعده:** هیچ تغییری بدون ثبت در مستند مربوطه «تمام» نیست. کامیت کد بدون
> به‌روزرسانی مستند = کار ناتمام.

1. قبل از کد، سند مربوطه را بخوان و اگر قاعده عوض می‌شود، اول ADR/سند را به‌روز کن.
2. در همان تغییر (همان PR) این‌ها را به‌روز کن:
   - قرارداد API → `backend/docs/API-CONTRACT.md` (+ `front/docs/API-LAYER.md`)
   - مجوز → `PermissionKeys.cs` + `permissions.js` + `docs/SECURITY.md`
   - نرخ → `docs/RATE-LIMITING.md` + `backend/docs/RATE-LIMITING.md`
   - موجودیت/مهاجرت → `backend/docs/PERSISTENCE.md`
   - متن/برچسب/ترجمه یا زبان جدید → `front/src/core/i18n/locales/` +
     `front/docs/I18N.md` (قواعد + وضعیت §۸) + `docs/CONVENTIONS.md`
   - الگوی UI/مسیر → `front/docs/UI-KIT.md` / `ROUTING-ACCESS.md`
   - تصمیم معماری → ADR در `docs/DECISIONS.md` + `ARCHITECTURE.md`
   - قاعدهٔ تازه → `docs/CONVENTIONS.md` + SKILL لایه
3. جدول کامل «تغییر → سند»: [`docs/DOCUMENTATION.md`](docs/DOCUMENTATION.md).
4. ایندکس‌ها (`docs/README.md`، `backend/docs/README.md`,
   `front/docs/README.md`) را برای سند جدید به‌روز کن.
5. `node scripts/check-docs.mjs` باید سبز باشد.

## ۴) الگوها

- فیچر بک‌اند: [`backend/docs/TEMPLATES.md`](backend/docs/TEMPLATES.md)
- فیچر فرانت: [`front/docs/TEMPLATES.md`](front/docs/TEMPLATES.md)
- افزودن موجودیت/مهاجرت: [`backend/docs/PERSISTENCE.md`](backend/docs/PERSISTENCE.md)
- مجوز: `docs/SECURITY.md` + `npm run check:permissions`

## ۵) پس از تغییر

1. بیلد/تست مربوطه را اجرا کن؛ خطا را نادیده نگیر و «سبز» را بدون خروجی نگو.
2. مستندات بخش ۳ و چک‌لیست [`docs/CHECKLISTS.md`](docs/CHECKLISTS.md) را اعمال کن.
3. در پاسخ نهایی: چه چیزی عوض شد، چه چیزی تأیید شد، کدام مستندها به‌روز شدند،
   چه چیزی باقی مانده.

## ۶) نکات محیط

- پورت پیش‌فرض بک‌اند ۷۰۰۰ و فرانت ۵۱۷۳ است. اگر پورت ۷۰۰۰ توسط نمونهٔ دیگری
  اشغال بود، برای تست
  `$env:ASPNETCORE_URLS='http://127.0.0.1:7100'`.
- `backend/.env` و `front/.env.local` محلی‌اند و کامیت نمی‌شوند.
- `dotnet ef` با `EF.IsDesignTime` گارد شده؛ خطای JWT در زمان طراحی طبیعی نیست.
- `front/.preview/` خروجی smoke است و کامیت نمی‌شود.
- اگر تغییری در `package.json`/`csproj` دادی، نسخه‌ها را pin نگه دار.
- مولد پروژه (`scripts/new-project.ps1`) کلمات عمومی مثل `outputTemplate` را
  حفظ می‌کند؛ جایگزینی کور «clinic» انجام نده.
