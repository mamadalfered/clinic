# مستندات فرانت‌اند

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

قواعد سطح پروژه در [`../../docs`](../../docs/README.md) است؛ این پوشه جزئیات
لایهٔ مرورگر را توضیح می‌دهد.

| سند | موضوع |
| --- | --- |
| [SKILL.md](./SKILL.md) | **دستورالعمل عملیاتی عامل** — قواعد، دستور پخت، تله‌ها، ثبت مستند |
| [ARCHITECTURE.md](./ARCHITECTURE.md) | لایه‌ها، مرز فیچرها، ساختار پوشه |
| [API-LAYER.md](./API-LAYER.md) | http، سرویس‌ها، کش، تمدید توکن |
| [ERROR-HANDLING.md](./ERROR-HANDLING.md) | AppError، نمایش خطا، فرم‌ها |
| [ROUTING-ACCESS.md](./ROUTING-ACCESS.md) | مسیرها، گاردها، مجوز، ۴۰۳/۴۰۴ |
| [UI-KIT.md](./UI-KIT.md) | توکن‌ها، کامپوننت‌ها، RTL، دسترسی‌پذیری |
| [I18N.md](./I18N.md) | چندزبانگی، کاتالوگ‌ها، قواعد کلید و پروتکل ادامهٔ کار |
| [ICONS.md](./ICONS.md) | فونت آیکون subset، مانیفست و روند افزودن آیکون |
| [SECURITY.md](./SECURITY.md) | توکن در مرورگر، XSS، رازها |
| [TESTING.md](./TESTING.md) | lint، مرزها، smoke، CI |
| [ONBOARDING.md](./ONBOARDING.md) | روز اول و افزودن فیچر |
| [TEMPLATES.md](./TEMPLATES.md) | اسکلت فیچر/صفحه/فرم |

## دستورها

```powershell
npm install
npm run dev
npm run build
npm run check        # lint + مرزها + مجوز + i18n + آیکون + لینک‌ها
npm run icons:subset # بازسازی فونت آیکون subset پس از تغییر مانیفست
npm run smoke        # نیازمند dev server (بک‌اند لازم نیست)
npm run audit        # دارایی‌ها و خطای کنسول در هر ۱۱۴ مسیر
npm run parity       # اسکرین‌شات اپ و پروتوتایپ برای مقایسهٔ ظاهر
```

## ابزار پروتوتایپ

تبدیل HTML پروتوتایپ (`Knowledge/html`) به صفحات این پروژه، دو اسکریپت
کمکی دارد (نیازمند Python و `lxml`):

| اسکریپت | کار |
| --- | --- |
| [`scripts/prototype/convert-pages.py`](../scripts/prototype/convert-pages.py) | تبدیل ۱۱۴ صفحهٔ HTML به `features/<x>/pages/*Page.jsx` (`--all` یا فهرست مسیر) |
| [`scripts/prototype/gen-panel-sidebars.py`](../scripts/prototype/gen-panel-sidebars.py) | تولید `app/navigation/panelSidebars.js` از سایدبار پنل‌های پروتوتایپ |
| [`scripts/parity-shots.mjs`](../scripts/parity-shots.mjs) | `npm run parity` — عکس هم‌شرایط اپ و پروتوتایپ (۱۴۴۰px، `PARITY_WIDTH` برای موبایل) |
| [`scripts/audit-assets.mjs`](../scripts/audit-assets.mjs) | `npm run audit` — پیمایش همهٔ مسیرها برای دارایی شکسته/خطای کنسول |
| [`scripts/prototype/parity-diff.py`](../scripts/prototype/parity-diff.py) | `python scripts/prototype/parity-diff.py` — جدول اختلاف چیدمان/کل نسبت به پروتوتایپ |

> خروجی هر دو، کد است؛ پس از اجرا `npm run check && npm run build` و بررسی
> چشمی لازم است. جزئیات تطابق ظاهر: [TESTING.md](./TESTING.md) §۳.

## قانون شمارهٔ یک

> کامپوننت هرگز axios صدا نمی‌زند، به `localStorage` دست نمی‌زند، و فیچر
> دیگر را import نمی‌کند. اگر لازم شد، یعنی مرز را اشتباه گذاشته‌ای.
