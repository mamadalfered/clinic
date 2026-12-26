# مسیریابی و دسترسی

> منبع حقیقت: [`../src/app/router/AppRouter.jsx`](../src/app/router/AppRouter.jsx).
> هر مسیر جدید باید هم‌زمان در همین سند ثبت شود.

## ۱) پوسته‌ها (Layouts)

| پوسته | فایل | چه‌چیزی دارد | مسیرها |
| --- | --- | --- | --- |
| `SiteLayout` | [`app/layout/SiteLayout.jsx`](../src/app/layout/SiteLayout.jsx) | هدر (`AppHeader`) + سایدبار نقش (`AppSidebar`/`useRoleSidebar`) + نوبار پایین (`SITE_BOTTOM_NAV`) | صفحات عمومی و کمکی |
| `AuthLayout` | [`app/layout/AuthLayout.jsx`](../src/app/layout/AuthLayout.jsx) | هدر با دکمهٔ بستن، بدون نوبار پایین | `/login`, `/admin-login` |
| `PanelLayout` | [`app/layout/PanelLayout.jsx`](../src/app/layout/PanelLayout.jsx) | هویت پنل + سایدبار از `PANEL_SIDEBARS.clinic` | `/clinic/*` |

## ۲) نقشهٔ مسیرها (وضعیت جاری)

### ۲.۱ عمومی — `SiteLayout`

| مسیر | صفحه | یادداشت |
| --- | --- | --- |
| `/` | `care/pages/CareHomePage` | خانهٔ کلینیک |
| `/terms` | `care/pages/TermsPage` | placeholder؛ متن نهایی در فاز امکانات |
| `/privacy` | `care/pages/PrivacyPage` | placeholder؛ متن نهایی در فاز امکانات |
| `/forbidden` | `care/pages/ForbiddenPage` | مقصد ریدایرکت `RequirePermission` |
| `/404`, `*` | `care/pages/NotFoundPage` | صفحهٔ ۴۰۴ |

### ۲.۲ ورود — `AuthLayout`

| مسیر | صفحه |
| --- | --- |
| `/login` | `auth/pages/LoginPage` (OTP موبایل) |
| `/admin-login` | `auth/pages/AdminLoginPage` (بوت‌استرپ ایمیل/رمز) |

> `CompleteProfilePage` (`/complete-profile`) هنوز در router ثبت نشده؛ وصل‌کردن
> آن به جریان OTP در فاز امکانات انجام می‌شود.

### ۲.۳ پنل کارکنان — `PanelLayout` (`/clinic/*`, مجوز `care.read`)

| مسیر | صفحه |
| --- | --- |
| `/clinic` | ریدایرکت به `/clinic/appointments` |
| `/clinic/appointments` | `care/pages/CareAppointmentsPage` |
| `/clinic/patients` | `care/pages/CarePatientsPage` |
| `/clinic/doctors` | `care/pages/CareDoctorsPage` |

## ۳) گاردها

- `GuestOnly` — کاربر واردشده صفحهٔ ورود را نمی‌بیند؛ به `/clinic/appointments`.
- `RequirePermission` — نبود مجوز → `/forbidden`.
- `RequireAuth` — مهمان → `/login` با `state.from`.
- گاردها فقط UX‌اند؛ مجوز واقعی سمت سرور با Policy بررسی می‌شود.

## ۴) ناوبری

| فایل | نقش |
| --- | --- |
| [`app/navigation/siteNav.js`](../src/app/navigation/siteNav.js) | `SITE_BOTTOM_NAV`، `isActiveRoute`، `bestActiveHref`، `panelKeyForRoles` |
| [`app/navigation/panels.js`](../src/app/navigation/panels.js) | هویت پنل `clinic` (لوگو/برند/داشبورد) |
| [`app/navigation/panelSidebars.js`](../src/app/navigation/panelSidebars.js) | سایدبار پنل (re-export از `shared/config/panelSidebars.js`) |

## ۵) افزودن مسیر جدید

1. صفحه در `features/<x>/pages` با `export default`.
2. `lazy` + `<Route>` در `AppRouter` زیر پوستهٔ درست.
3. در صورت نیاز آیتم منو در `siteNav`/`panelSidebars`.
4. ثبت مسیر در همین سند.
5. بررسی: رفرش مستقیم، لینک فعال، `npm run check` و `npm run build` سبز.

## ۶) خطاهای مسیر

- ۴۰۴: صفحهٔ «پیدا نشد» با دکمهٔ بازگشت؛ مسیر ناشناخته همیشه ۴۰۴ (نه ریدایرکت به `/login`).
- مسیر شخصی برای مهمان: `/login` با `state.from`.
- ریدایرکت‌ها همیشه `replace` تا تاریخ مرورگر آلوده نشود.
