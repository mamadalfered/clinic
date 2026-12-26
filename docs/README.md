# مستندات پروژه

این پوشه «قواعد سطح پروژه» را نگه می‌دارد: تصمیم‌های معماری، قراردادهای مشترک
بین بک‌اند و فرانت، امنیت، خطا، آزمون و مسیر ساخت پروژهٔ تازه.

> ⚠️ قاعدهٔ طلایی: هر تغییری که رفتار مشترک بک‌اند/فرانت را عوض کند (قرارداد خطا،
> کد وضعیت، نام هدر، کلید مجوز، سیاست نرخ) باید **همین‌جا** و در مستند لایهٔ
> مربوطه به‌روز شود. مستند قدیمی‌تر از کد، بدتر از نداشتن مستند است.

## از کجا شروع کنم؟

| اگر… | بخوان |
| --- | --- |
| می‌خواهم برنامهٔ محصول و نقشهٔ راه کلینیک را ببینم | [clinic-app-plan.md](./clinic-app-plan.md) — دامنه، نقش‌ها، مدل داده، فازها |
| می‌خواهم تصویر کامل و به‌روز پروژه را ببینم | [PROJECT-DOCUMENT.md](./PROJECT-DOCUMENT.md) — مستند وضعیت جاری |
| عامل هوش مصنوعی هستم / کار را ادامه می‌دهم | [SKILL.md](./SKILL.md) — دستورالعمل عملیاتی و پروتکل مستندسازی |
| تازه به پروژه اضافه شده‌ام | [GETTING-STARTED.md](./GETTING-STARTED.md) |
| می‌خواهم معماری را بفهمم | [ARCHITECTURE.md](./ARCHITECTURE.md) |
| می‌خواهم کد بزنم | [CONVENTIONS.md](./CONVENTIONS.md) + مستند همان لایه |
| متن/برچسب اضافه می‌کنم یا زبان جدید | [front/docs/I18N.md](../front/docs/I18N.md) — کاتالوگ، قواعد کلید و چک‌لیست ادامه |
| باید تغییری را مستند کنم | [DOCUMENTATION.md](./DOCUMENTATION.md) |
| پروژهٔ جدید از این قالب می‌سازم | [NEW-PROJECT.md](./NEW-PROJECT.md) |
| درگیر خطا/پاسخ API هستم | [ERROR-HANDLING.md](./ERROR-HANDLING.md) |
| موضوع امنیتی دارم | [SECURITY.md](./SECURITY.md) + [SECURITY-SKILL](./skills/SECURITY-SKILL.md) |
| نرخ درخواست را تنظیم می‌کنم | [RATE-LIMITING.md](./RATE-LIMITING.md) |
| باید پایش/لاگ اضافه کنم | [OBSERVABILITY.md](./OBSERVABILITY.md) |
| تست می‌نویسم یا CI می‌سازم | [TESTING.md](./TESTING.md) |
| می‌خواهم استقرار دهم | [DEPLOYMENT.md](./DEPLOYMENT.md) |
| می‌خواهم مرور نهایی کنم | [CHECKLISTS.md](./CHECKLISTS.md) |
| دلیل یک تصمیم را می‌خواهم | [DECISIONS.md](./DECISIONS.md) |

## وضعیت پروژه

این مخزن روی چهارچوب تیم ساخته شده و دامنهٔ آن به **مدیریت کلینیک** تبدیل شده
است. اسکلت (احراز هویت، مجوز، قرارداد، تم RTL، ابزار) آماده است و اولین برش
عمودی دامنه (`Care`: بیمار/پزشک/خدمت/برنامهٔ حضور/نوبت) پیاده شده. فازها و
کارهای باز در [clinic-app-plan.md](./clinic-app-plan.md) §۱۴ و §۱۷ تعریف شده‌اند.

## مستندات لایه‌ها

- **بک‌اند:** [`backend/docs/`](../backend/docs/README.md) — معماری لایه‌ای، قواعد
  کدنویسی، قرارداد API، امنیت، نرخ، persistence، آزمون، الگوهای کپی‌شدنی و
  [`SKILL.md`](../backend/docs/SKILL.md) برای عامل.
- **فرانت‌اند:** [`front/docs/`](../front/docs/README.md) — معماری فیچری، لایهٔ API،
  خطا، مسیریابی و دسترسی، UI Kit، تم، امنیت، آزمون، الگوها و
  [`SKILL.md`](../front/docs/SKILL.md) برای عامل.

## نقشهٔ سریع مخزن

```
Clinic/
├── docs/                 ← قواعد سطح پروژه + برنامهٔ محصول کلینیک
├── backend/              ← .NET 8 Clean Architecture
│   ├── docs/             ← قواعد بک‌اند
│   ├── 1.Core/           ← دامنه و قراردادها
│   ├── 2.Application/    ← UseCaseها و DTOها
│   ├── 3.Infrastructure/ ← EF Core، توکن، هش، مخازن
│   ├── 4.EndPoints/      ← API، Middleware، کنترلرها
│   └── Tests/            ← xUnit
├── front/                ← React 19 + Vite + Tailwind 4
│   ├── docs/             ← قواعد فرانت
│   ├── src/app/          ← پوسته، مسیرها، Providerها
│   ├── src/core/         ← HTTP، احراز هویت، دسترسی، تم، ابزار
│   ├── src/shared/       ← UI Kit و hookهای عمومی
│   └── src/features/     ← فیچرهای کسب‌وکار
├── deploy/               ← Docker Compose، Nginx، Dockerfile
└── scripts/              ← ساخت پروژهٔ تازه + بررسی مستندات
```
