---
name: ifarm-frontend
description: Build, extend, review or document the iFarm Plus frontend — React 19 (plain JSX, no TypeScript), Vite 8, Tailwind 4 with semantic tokens, React Router 7, TanStack Query 5, axios single-flight refresh, Zustand, Persian RTL multi-panel UI (site, company, farm, vet, consultant, seller, jobseeker, superadmin). Includes layout/header variants, feature boundaries, prototype-parity workflow, traps and the mandatory documentation-update rule.
whenToUse: Use when adding a page/feature/route/component/form/query, wiring an API endpoint, changing permissions/theme/navigation, matching a prototype HTML page, reviewing frontend compliance, or fixing a UI bug.
---

# SKILL — فرانت iFarm Plus

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

**قبل از کد کامل بخوان.** مرجع تفصیلی: [`ARCHITECTURE.md`](./ARCHITECTURE.md)،
[`ROUTING-ACCESS.md`](./ROUTING-ACCESS.md)، [`UI-KIT.md`](./UI-KIT.md)،
[`I18N.md`](./I18N.md)، [`API-LAYER.md`](./API-LAYER.md). الگوی فیچر:
[`TEMPLATES.md`](./TEMPLATES.md).

## ۰) قاعدهٔ صفر

قبل از ساختن هر چیز:

1. `src/app/router/AppRouter.jsx` — نقشهٔ مسیرها و پوسته‌ها.
2. `src/app/navigation/siteNav.js` + `panels.js` + `panelSidebars.js` — ناوبری.
3. `src/index.css` — توکن‌ها؛ **کلاس جدید یعنی توکن جدید**.
4. `src/core/api/http.js` و `src/core/access/permissions.js` — قرارداد شبکه/مجوز.
5. `Knowledge/html2/<page>.html` — پروتوتایپ مرجع ظاهر همان صفحه.

## ۱) پشته و ساختار

| مورد | مقدار |
| --- | --- |
| React | 19، JSX خالص (**بدون TypeScript**) |
| Vite | 8 (Rolldown) |
| Tailwind | 4، بدون `tailwind.config.js`، توکن در `index.css` |
| Router | 7 (`react-router-dom`) |
| دادهٔ سرور | TanStack Query 5 |
| وضعیت کلاینت | Zustand 5 (auth/theme/toast) |
| فرم | RHF 7 + zod 4 (`useZodForm`) |
| HTTP | axios (`api`, `publicApi`) |
| فونت/آیکون | Vazirmatn self-host + Material Symbols Outlined |
| چندزبانگی | i18next 27 + react-i18next 18؛ کاتالوگ در `src/core/i18n` ([I18N.md](./I18N.md)) |

```
src/
├── config/env.js        env + STORAGE_KEYS + QUERY_KEYS
├── index.css            توکن‌ها + @theme + لایه‌های پایه
├── core/                api، errors، auth، access، storage، query، theme، ui/toast، utils
├── shared/              ui/*، forms/useZodForm، hooks/useDebouncedValue
├── app/                 layout/*، navigation/*، router، guards، providers، ErrorBoundary
└── features/            site، news، catalog، services، jobs، ads، checklist، chat،
                         billing، auth، profile، company، farm، sv، vet، consultant،
                         seller، jobseeker، admin، misc
```

وابستگی: `app → features → shared → core → config`؛ feature→feature ممنوع.

## ۲) قاعده‌های غیرقابل‌نقض

1. هیچ کامپوننتی `axios`/`fetch` مستقیم صدا نمی‌زند؛ فقط `services` فیچر.
2. `localStorage` فقط در `core/storage.js`.
3. هر تاریخ نمایشی از `core/utils/date.js`؛ ارسال به API ISO.
4. هر عدد/مبلغ از `formatNumber`/`formatCurrency`.
5. رنگ فقط توکن معنایی؛ کلاس خام (`bg-indigo-600`) ممنوع.
6. هر صفحه `export default` دارد (لازمهٔ `lazy`).
7. feature→feature ممنوع (بدون استثنا).
8. `Can`/`RequirePermission` فقط UX؛ سرور منبع حقیقت.
9. دادهٔ سرور با React Query؛ `useEffect` برای واکشی ممنوع.
10. هر تغییر در مستندات ثبت شود (§۶).
11. متن کاربری جدید hardcoded نیست؛ کلید `fa` و `en` هم‌زمان و
    `npm run check:i18n` سبز ([I18N.md](./I18N.md)).

## ۳) دستور پخت — صفحهٔ جدید (فاز UI)

1. صفحه را در `features/<x>/pages` بساز؛ مارکاپ را از HTML پروتوتایپ بگیر.
2. کلاس‌ها را **همان** پروتوتایپ نگه دار؛ فقط رنگ خام → توکن.
3. `lazy` + `<Route>` در `AppRouter` زیر پوستهٔ درست
   (`SiteLayout` / `PanelLayout` / `AdminLayout` / `AuthLayout`).
4. اگر صفحه در منو دیده می‌شود، آیتم را به `siteNav` یا `panelSidebars` اضافه کن.
5. مسیر را در [`ROUTING-ACCESS.md`](./ROUTING-ACCESS.md) ثبت کن.
6. بررسی چشمی با dev server و مقایسه با پروتوتایپ (عرض ۳۹۰ و ۱۴۴۰).

## ۴) دستور پخت — فیچر/Endpoint/فرم/فهرست (فاز API)

**فیچر:** `services` → `hooks` → `schemas` → `components` → `pages` → مسیر/منو.

**Endpoint جدید:**

```js
// features/catalog/services/companiesApi.js
import { api } from '@/core/api/http';
export const getCompanies = (params) => api.get('/companies', { params });
```

- یک تابع = یک Endpoint؛ دادهٔ خالص (پوشش `ApiResponse` در http باز می‌شود).
- Query Key از `QUERY_KEYS`؛ پس از mutation `invalidateQueries`.
- خطا را دستی catch/Toast نکن؛ `notifyError`/`useMutation` مدیریت می‌کند.

**فرم:** schema در `schemas`، `useZodForm`، `handleSubmit`، خطای ۴۰۰ با
`setServerErrors`/`notifyError`؛ دکمه `loading={isPending}`.

**فهرست:** فیلتر/صفحه در URL (`useSearchParams`)، `useDebouncedValue`،
`placeholderData: keepPreviousData`، `DataTable` + `Pagination` +
`EmptyState`/`ErrorState`.

## ۵) قراردادها

- `http.js` پاسخ `ApiResponse` را باز می‌کند و `data` می‌دهد؛ خطا `AppError`.
- ۴۰۱ → تمدید single-flight؛ شکست → `auth:expired` → `/login`.
- هرگز `POST /auth/refresh` دستی نزن (چرخش توکن می‌شکند).
- صفحه‌بندی: `items,totalCount,page,pageSize,totalPages,hasPrevious,hasNext`.
- مجوزها: ۸۷ کلید `منبع.عمل` (A1) — آینهٔ دقیق `PermissionKeys.cs`. هر کلید
  هم‌زمان در `PermissionKeys.cs`، `permissions.js` و `docs/SECURITY.md`
  ثبت می‌شود؛ `npm run check:permissions` نگهبان است.

## ۶) تله‌ها

- **Tailwind v4** پیکربندی JS ندارد؛ کلاس جدید = توکن در `index.css`.
- **گرادیان:** پیش‌فرض v4 در `oklab` است و با پروتوتایپ (`sRGB`) فرق رنگی
  دارد؛ برای تطابق از `bg-linear-to-*/srgb` استفاده کن.
- **آیکون Material:** قاعدهٔ ۲۴px در `@layer components` است؛ برای ۲۰px
  باید `text-[20px]` صریح بدهی. فونت subset است؛ آیکون تازه بدون
  `npm run icons:update && npm run icons:subset` به متن لاتین تبدیل می‌شود
  ([ICONS.md](./ICONS.md)).
- **ارتفاع هدر:** گونه‌های هدر ارتفاع متفاوت دارند (`HEADER_HEIGHT` در
  `SiteLayout`)؛ صفحه نباید `pt-*` مخصوص هدر بدهد.
- **کشوی موبایل نداریم:** ناوبری موبایل فقط نوبار شناور پایین است.
- **`.product-grid-horizontal`** فقط زیر `48rem` فعال است؛ با `md:hidden`
  ترکیب نکن که بجنگند.
- **`localStorage.getItem('accessToken')`** غلط است؛ فقط `tokenStorage`.
- **`moment(...)`** تاریخ میلادی می‌دهد؛ ممنوع.
- **`useEffect` + `setState`** برای واکشی/بستن منو خطای lint است؛ وضعیت را
  به مسیر گره بزن.
- **`useMatches`** فقط با data router کار می‌کند؛ این پروژه `BrowserRouter`
  دارد، پس از `useLocation` استفاده کن.
- **Vite 8** `manualChunks` فقط تابعی است.
- **`.ps1`** بدون BOM فارسی را خراب می‌کند.
- **متن JSX:** `>`, `<`, `{`, `}` در متن باید escape شوند وگرنه build می‌شکند.
- **کلید i18n:** کلید خام در UI یعنی `initI18n` قبل از رندر اجرا نشده یا نام‌فضا
  غلط است؛ `t` فقط نام‌فضای `useTranslation` را می‌بیند. `dir` را در کامپوننت
  نگذار — فقط `languages.json` روی `<html>`.
- **کلید پویا:** `t(\`errors.${code}\`)` ممنوع؛ نگاشت صریح بساز تا
  `check:i18n` و جست‌وجو کلید را ببینند.

## ۷) تأیید و ثبت مستندات

```powershell
cd front
npm run check      # lint + boundaries + permissions + i18n
npm run check:i18n # فقط هم‌گامی کاتالوگ‌های زبان
npm run build
npm run smoke      # نیازمند dev server (بک‌اند لازم نیست)
npm run parity -- "^/admin"   # اسکرین‌شات تطبیقی با پروتوتایپ (اختیاری)
node ../scripts/check-docs.mjs
```

| تغییر | سند |
| --- | --- |
| مسیر/گارد/منو/پوسته | [`ROUTING-ACCESS.md`](./ROUTING-ACCESS.md) |
| کامپوننت/توکن/هدر/چیدمان | [`UI-KIT.md`](./UI-KIT.md) |
| لایه‌ها/فیچرها/جریان داده | [`ARCHITECTURE.md`](./ARCHITECTURE.md) |
| سرویس/کش/تمدید | [`API-LAYER.md`](./API-LAYER.md) |
| الگوی فرم/جدول/خطا | [`TEMPLATES.md`](./TEMPLATES.md) / [`ERROR-HANDLING.md`](./ERROR-HANDLING.md) |
| تطابق با پروتوتایپ | [`TESTING.md`](./TESTING.md) §۳ |
| متن/برچسب/زبان جدید | [`I18N.md`](./I18N.md) (وضعیت §۸) + `src/core/i18n/locales/` |
| قاعدهٔ تازه | همین فایل + [`../docs/CONVENTIONS.md`](../../docs/CONVENTIONS.md) |
| تصمیم معماری | ADR در [`../docs/DECISIONS.md`](../../docs/DECISIONS.md) |

قاعدهٔ کامل: [`../docs/DOCUMENTATION.md`](../../docs/DOCUMENTATION.md).
