# شروع کار در فرانت‌اند

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

## روز اول

1. [`ARCHITECTURE.md`](./ARCHITECTURE.md) و [`ROUTING-ACCESS.md`](./ROUTING-ACCESS.md)
   را بخوان؛ نقشهٔ پوسته‌ها و مسیرها را در `AppRouter` ببین.
2. `npm install` و `npm run dev`؛ `/` و `/login` و `/admin` را باز کن.
3. یک صفحه را با پروتوتایپ مقایسه کن: `Knowledge/html2/home.html` ↔ `/`.
4. `npm run check` و `npm run build` را اجرا کن.
5. یک متن ثابت در یک صفحه عوض کن و ببین مسیر (صفحه → پوسته → ناوبری) چطور
   کار می‌کند؛ بعد برگردان.

## نقشهٔ ذهنی

| سؤال | پاسخ |
| --- | --- |
| ظاهر مرجع کجاست؟ | `Knowledge/html2/*.html` (پروتوتایپ) |
| مارکاپ صفحه‌ها کجاست؟ | `features/<x>/pages/*Page.jsx` |
| پوسته/هدر کجاست؟ | `app/layout/*` (+ `layout/site/*`) |
| آیتم منو کجاست؟ | `app/navigation/siteNav.js` / `panels.js` / `panelSidebars.js` |
| دادهٔ سرور کجا؟ (فاز بعد) | React Query در hook فیچر |
| وضعیت نشست کجا؟ | `core/auth/auth.store.js` |
| تماس با API کجا؟ | `services` فیچر |
| خطا کجا نمایش؟ | `notifyError` / `ErrorState` / `Field` |
| مجوز کجا؟ | `Can` (UX) + گارد مسیر + سرور |
| رنگ/فاصله از کجا؟ | توکن‌های `index.css` |
| env کجا خوانده می‌شود؟ | فقط `config/env.js` |

## افزودن صفحه

1. صفحه را در `features/<x>/pages/<Name>Page.jsx` بساز (`export default`).
2. مارکاپ و کلاس‌ها را از HTML پروتوتایپ بگیر؛ رنگ خام را با توکن عوض کن.
3. مسیر را در `AppRouter` زیر پوستهٔ درست اضافه کن (`lazy`).
4. اگر در منو دیده می‌شود، آیتم را به `siteNav`/`panelSidebars` اضافه کن.
5. مسیر را در [`ROUTING-ACCESS.md`](./ROUTING-ACCESS.md) ثبت کن.
6. `npm run check && npm run build`؛ سپس مقایسهٔ چشمی ۳۹۰px و ۱۴۴۰px.

## افزودن فیچر کامل (فاز API)

1. `services/<x>Api.js` — list/get/create/update/remove.
2. `hooks/use<X>.js` — Query Key از `QUERY_KEYS` + mutation + invalidate + toast.
3. `schemas/<x>Schema.js` — zod + مقدار پیش‌فرض.
4. `pages/*` — `PageHeader` + فیلتر + `DataTable` + `Pagination` + حالت‌های
   چهارگانه + `ConfirmDialog` برای حذف.
5. مسیر + گارد مجوز؛ `PAGE` title در صفحه.
6. `permissions.js` و `PermissionKeys.cs` هم‌زمان؛ `npm run check:permissions`.
7. `npm run check && npm run build`.

> برای کد آماده: [TEMPLATES.md](./TEMPLATES.md).

## دیباگ

| نشانه | بررسی |
| --- | --- |
| صفحه سفید | کنسول مرورگر؛ `ErrorBoundary`؛ خطای import/lazy |
| محتوا زیر هدر می‌رود | گونهٔ هدر و `HEADER_HEIGHT` در `SiteLayout` |
| کارت‌ها در موبایل به‌هم می‌ریزند | قاعدهٔ `@media` در `index.css` (مثل `.product-grid-horizontal`) |
| گرادیان رنگش فرق دارد | `bg-linear-to-*/srgb` استفاده کن |
| آیتم فعال اشتباه است | `bestActiveHref` و طول مسیرها |
| ۴۰۱ حلقه‌ای (فاز API) | `Jwt:Key` عوض شده؛ ساعت سیستم؛ refresh token باطل |
| ۴۰۳ با وجود منو | کلید مجوز فرانت/بک‌اند یکی نیست؛ `/auth/me` را ببین |
| دادهٔ کهنه | `queryKey` یا `invalidateQueries` |
| CORS | پروکسی Vite (`VITE_DEV_API_TARGET`) یا `Cors:AllowedOrigins` |
| استایل اعمال نمی‌شود | توکن در `@theme` نیست یا کلاس پویا ساخته شده |
| تم نمی‌ماند | `initTheme` قبل از رندر؛ کلید `ifarm.theme` |

## قواعد غیرقابل‌مذاکره

- کامپوننت بدون axios/`localStorage`.
- رنگ خام ممنوع؛ RTL با ویژگی‌های منطقی.
- feature→feature ممنوع؛ `npm run check` قبل از PR.
- هر تغییر در مستند مربوطه ثبت شود (`node scripts/check-docs.mjs` سبز).
