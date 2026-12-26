# معماری فرانت‌اند

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

## ۱) لایه‌ها

```
src/
├── app/        ← ترکیب: پوسته‌ها، مسیرها، ناوبری، گاردها، Providerها
├── core/       ← زیرساخت بدون UI: HTTP، احراز هویت، دسترسی، تم، Toast، i18n
├── shared/     ← UI Kit و hookهای عمومی
├── features/   ← قلمروهای کسب‌وکار (صفحه‌محور در این فاز)
└── config/     ← تنها محل خواندن env
```

قاعدهٔ وابستگی:

```
app ─────▶ features ─────▶ shared ─────▶ core ─────▶ config
 └──────────────────────────┴──────────────┘
```

- `core` و `shared` هرگز از `features` import نمی‌کنند.
- `features` هرگز از `app` import نمی‌کند.
- فیچرها هرگز فیچر دیگر را import نمی‌کنند (استثنای قدیمی `dashboard` حذف شد).
- اجرای قاعده: `npm run check:boundaries` (اسکن همهٔ فایل‌های `src`).

## ۲) ساختار یک فیچر

```
features/jobs/
├── components/     قطعه‌های قابل استفادهٔ مجدد (JobCard، …)
├── constants.js    برچسب/آیکون/گزینه‌ها (نه دادهٔ نمونه)
├── hooks/          useQuery/useMutation؛ تنها راه دسترسی صفحه به داده
├── pages/          فقط ترکیب: چیدمان + هوک + کامپوننت
└── services/       تنها لایه‌ای که `core/api/http` را می‌شناسد
```

ساختار کامل (وقتی فرم دارد):

```
features/auth/
├── components/     OtpInput، RoleGrid
├── constants.js    OTP_LENGTH، ROLE_ICONS
├── hooks/          useRequestOtp، useVerifyOtp، useCompleteProfile
├── pages/          LoginPage، CompleteProfilePage
├── schemas/        authSchemas.js (zod)
└── services/       authApi.js
```

قاعده‌ها:

1. هر صفحه **یک کامپوننت پیش‌فرض (default export)** است تا `lazy` کار کند.
2. صفحه فقط «ترکیب» است: چیدمان، صدا زدن هوک، پاس‌دادن props به
   کامپوننت‌ها. **سقف نرم ۳۵۰ خط** برای هر صفحه؛ از این بیشتر یعنی باید
   قطعه‌ها به `components/` و منطق به `hooks/` برود.
3. صفحه هرگز `core/api/http` (یا `axios`) را import نمی‌کند و بهتر است
   سرویس را هم مستقیم import نکند؛ واسطهٔ آن `hooks/` است.
4. هر فیچر با `services/` باید `hooks/` داشته باشد (وگرنه کش/لود/خطا در
   صفحه‌ها تکرار می‌شود).
5. فرم‌ها با `schemas/` (zod) اعتبارسنجی می‌شوند؛ پیام فارسی، و سرور مرجع
   نهایی است.
6. در ریشهٔ فیچر فقط `constants.js`/`index.js` مجاز است؛ پوشهٔ دیگری نساز.
7. این قاعده با `npm run check:structure` اجرا می‌شود و بدهی فعلی در
   [`scripts/structure-baseline.json`](../scripts/structure-baseline.json)
   ثبت است (با `--update` بازتولید می‌شود).

- الگوی کامل فایل‌ها: [`TEMPLATES.md`](./TEMPLATES.md).

## ۳) لایهٔ `app`

| فایل | مسئولیت |
| --- | --- |
| [`app/layout/AppHeader.jsx`](../src/app/layout/AppHeader.jsx) | **تنها هدر پروژه** — ۷ گونه برای سایت/پنل/ادمین/ورود؛ همهٔ پوسته‌ها همین را رندر می‌کنند |
| [`app/layout/AppSidebar.jsx`](../src/app/layout/AppSidebar.jsx) | **تنها سایدبار پروژه** — کادر دسکتاپ + `IconGrid`ها |
| [`app/navigation/useRoleSidebar.js`](../src/app/navigation/useRoleSidebar.js) | سایدبار **به نقش** (نه به صفحه): گروه‌ها + آیتم فعال + برند پنل |
| [`app/layout/SiteLayout.jsx`](../src/app/layout/SiteLayout.jsx) | پوستهٔ سایت: هدر مشترک + سایدبار نقش + نوبار پایین + پیش‌رول + ارتفاع هدر بر اساس گونه |
| [`app/layout/AuthLayout.jsx`](../src/app/layout/AuthLayout.jsx) | پوستهٔ ورود: هدر مشترک (گونهٔ `auth`)، بدون نوبار پایین |
| [`app/layout/PanelLayout.jsx`](../src/app/layout/PanelLayout.jsx) | پنل نقش‌محور: `useRoleSidebar(panelKey)` + همان هدر/سایدبار مشترک |
| [`app/layout/site/IconGrid.jsx`](../src/app/layout/site/IconGrid.jsx) | گرید آیکونی سایدبار |
| [`app/layout/site/BottomNav.jsx`](../src/app/layout/site/BottomNav.jsx) | نوبار شناور پایین |
| [`app/navigation/siteNav.js`](../src/app/navigation/siteNav.js) | دسته‌های سایت، نوبار، تشخیص آیتم فعال و گونهٔ هدر |
| [`app/navigation/panels.js`](../src/app/navigation/panels.js) | متادیتای پنل‌ها (برند، برچسب، پلن) |
| [`app/navigation/panelSidebars.js`](../src/app/navigation/panelSidebars.js) | اقلام سایدبار پنل‌ها (تولیدشده از پروتوتایپ) |
| [`app/router/AppRouter.jsx`](../src/app/router/AppRouter.jsx) | نقشهٔ مسیرها با `lazy` |
| [`app/guards/RouteGuards.jsx`](../src/app/guards/RouteGuards.jsx) | `RequireAuth`, `RequirePermission`, `GuestOnly` (فاز API) |
| [`app/providers/AppProviders.jsx`](../src/app/providers/AppProviders.jsx) | `ErrorBoundary` → Query → Router → Toast |

### تنوع پوسته‌ها

- ارتفاع هدر در `SiteLayout` با `HEADER_HEIGHT` تعریف شده و `main` همان
  ارتفاع را به‌عنوان `padding-top` می‌گیرد؛ صفحه نباید خودش offset بدهد.
- `MAIN_CLASS` هر گونهٔ هدر کلاس `main` را تعیین می‌کند (مثلاً فرم‌های بلند
  `pb-28` می‌گیرند).
- سایدبار فقط `lg` به بالا نمایش داده می‌شود؛ موبایل نوبار پایین دارد و
  **کشو ندارد**.

## ۴) لایهٔ `core`

| فایل | مسئولیت |
| --- | --- |
| `api/http.js` | axios، باز کردن `ApiResponse`، تمدید single-flight، `AppError` |
| `auth/auth.store.js` | وضعیت نشست (zustand) + مجوزها |
| `auth/bootstrap.js` | هم‌ترازی `/auth/me` پیش از رندر |
| `auth/useAuth.js` | hookهای وضعیت/مجوز |
| `access/permissions.js` | آینهٔ ۷ کلید مجوز بک‌اند |
| `access/Can.jsx` | نمایش شرطی بر اساس مجوز |
| `storage.js` | تنها محل `localStorage` + توکن‌ها |
| `errors/AppError.js` | خطای یکسان + نگاشت axios |
| `query/queryClient.js` | پیش‌فرض‌های React Query |
| `theme/theme.store.js` | تم روشن/تاریک/سیستم |
| `i18n/*` | i18next، کاتالوگ‌ها، `dir`/زبان ([I18N.md](./I18N.md)) |
| `ui/toast.store.js` | اعلان‌ها |
| `utils/*` | عدد/تاریخ فارسی، `cn` |

## ۵) جریان داده (پس از B9–B14: API-محور)

```
کامپوننت → hook (useQuery/useMutation) → service (features/*/services) → http → API
                                        ↖ cache/invalidate
```

- دادهٔ سرور در React Query می‌ماند، نه zustand؛ zustand فقط وضعیت کلاینت
  (نشست، تم، Toast) است.
- پس از mutation، `invalidateQueries` با کلیدهای `QUERY_KEYS`.
- همهٔ صفحه‌ها دادهٔ اطلاعاتی را از API می‌خوانند (ADR-022)؛ هیچ آرایهٔ نمونه در
  صفحه/کامپوننت/`constants.js` نمی‌ماند و گارد `check:no-inline-data` با
  خط پایهٔ خالی آن را تضمین می‌کند. صفحاتِ نیازمند ورود، کوئری را با
  `enabled: isAuthenticated` خاموش می‌کنند تا مهمان درخواست ۴۰۱ نفرستد.

### ۵-۱) تولید صفحه از پروتوتایپ

صفحه‌های این فاز با مولد ساخته شده‌اند، نه دست‌نویس؛ ابزارها:

| فایل | نقش |
| --- | --- |
| [`scripts/prototype/convert-pages.py`](../scripts/prototype/convert-pages.py) | تبدیل HTML → JSX برای ۱۱۴ صفحه + پچ‌های ویژه (خانه/درباره/تبلیغات) |
| [`scripts/prototype/gen-panel-sidebars.py`](../scripts/prototype/gen-panel-sidebars.py) | تولید `app/navigation/panelSidebars.js` از سایدبار پنل‌ها |
| [`scripts/prototype/pages.json`](../scripts/prototype/pages.json) | نقشهٔ «مسیر ↔ فایل HTML» که ابزار تطابق می‌خواند |
| [`scripts/parity-shots.mjs`](../scripts/parity-shots.mjs) | `npm run parity` — اسکرین‌شات هم‌شرایط اپ و پروتوتایپ (۱۴۴۰px؛ `PARITY_WIDTH` برای عرض دیگر)؛ شناسهٔ واقعی مسیرهای پویا را از API می‌گیرد (`PARITY_API_URL`) |
| [`scripts/audit-assets.mjs`](../scripts/audit-assets.mjs) | `npm run audit` — پیمایش ۱۱۴ مسیر: دارایی ۴۰۴، خطای کنسول، `pageerror` |
| [`scripts/prototype/parity-diff.py`](../scripts/prototype/parity-diff.py) | تفکیک خطای چیدمان از ناحیهٔ عکس در خروجی `parity` (`--all` جدول کامل، `--below` آستانه) |

قواعد تبدیل که در مولد کدگذاری شده‌اند (تغییرشان نیازمند بازتولید و پاریتی است):

| قاعده | چرا |
| --- | --- |
| هر گرهٔ سطح `main` با **تگ خودش** رندر می‌شود (نه فقط فرزندان) | نگه‌داشتن رَپِرهای `data-tab` (`product`) و ستون‌های چیدمان؛ حذفشان ارتفاع/تب‌های صفحه را خراب می‌کرد |
| عناصر بیرون از `<main>` هم به انتهای صفحه اضافه می‌شوند | پروتوتایپ پنل‌ها/نوارهای فیلتر را گاهی بیرون پوسته گذاشته (`admin/news`, `khadamtdahmandegan`) |
| `url(...)` نسبی → `/assets/img/...` و عکس اینترنتی → نسخهٔ محلی هم‌شناسه | کارکرد آفلاین و یکسان‌بودن عکس‌ها در همهٔ مسیرهای تودرتو |
| `md:text-<token>` + کلاس وزن → افزودن `md:font-*` هم‌ارز | در Tailwind v3 پروتوتایپ، توکن واکنش‌گرا بعد از `font-bold` می‌آید و وزن ۶۰۰ را برمی‌گرداند؛ v4 برعکس است |
| `value`/`checked` → `defaultValue`/`defaultChecked`، `option[selected]` → `defaultValue` روی `select` | فرم‌های ثابت باید قابل ویرایش بمانند و React هشدار فقط‌خواندنی ندهد |
| `data-*` به‌صورت kebab-case می‌ماند | React ویژگی `dataImg` را نمی‌شناسد؛ `data-img` معتبر است |
| انیمیشن/تب/مودال پروتوتایپ حذف نمی‌شود، فقط ایستا می‌شود | ظاهر باید یکسان بماند؛ رفتار در فاز API می‌آید |

- خروجی مولد **کد مالکیت‌دار** است؛ پچ‌های لازم را به مولد اضافه کن، نه به
  فایل تولیدشده (وگرنه با اجرای بعدی از دست می‌رود).
- رفتارهای تعاملی پروتوتایپ (تب، مودال، OTP، سبد خرید) در این فاز ثابت‌اند و
  در گام «اتصال به API» با state واقعی جایگزین می‌شوند.

## ۶) راه‌اندازی

`main.jsx`:

1. `initTheme()` پیش از رندر (جلوگیری از FOUC).
2. `bootstrapSession()` سپس `root.render`.
3. `StrictMode`.

## ۷) مرزهای ممنوع (اجباری)

| ممنوع | جایگزین |
| --- | --- |
| `axios` در کامپوننت | `services` فیچر |
| `fetch` مستقیم | `core/api/http` |
| `localStorage` بیرون از `storage.js` | `storage`/`tokenStorage` |
| import فیچر از فیچر | `shared` یا سرویس مشترک |
| رنگ خام (`bg-indigo-600`) | توکن (`bg-primary`) |
| `dangerouslySetInnerHTML` | متن ساده / sanitize |
| کشوی موبایل / سایدبار کشویی | نوبار پایین + گرید آیکونی |

`npm run check` (lint + boundaries + permissions) این‌ها را اجرا می‌کند.
