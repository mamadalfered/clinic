# UI Kit و تم

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

> منبع حقیقت توکن‌ها: [`../src/index.css`](../src/index.css). در Tailwind 4
> فایل `tailwind.config.js` وجود ندارد؛ هر توکن با `@theme` در همان CSS به
> کلاس تبدیل می‌شود.

## ۱) توکن‌های طراحی (iFarm Plus)

| گروه | توکن‌ها | نمونهٔ کلاس |
| --- | --- | --- |
| برند | `primary`, `primary-container`, `primary-light`, `primary-fg`, `on-primary`, `on-primary-container`, `primary-fixed`, `primary-fixed-dim` | `bg-primary text-primary-fg` |
| ثانویه (طلایی) | `secondary`, `secondary-container`, `on-secondary`, `on-secondary-container`, `secondary-fixed` | `bg-secondary-container text-on-secondary-container` |
| سطح | `canvas`, `surface`, `surface-container-lowest/low/(default)/high/highest`, `surface-dim`, `surface-variant`, `inverse-surface` | `bg-surface-container-lowest` |
| متن | `on-surface`, `on-surface-variant`, `outline`, `outline-variant`, `inverse-on-surface` | `text-on-surface-variant` |
| وضعیت | `success`, `warning`, `error`, `info` (+`-soft`, `-container`, `on-*`) | `text-success`, `bg-error/10` |
| VIP | `vip-gold`, `vip-silver`, `vip-bronze` | `text-vip-gold` |
| تایپوگرافی | `display-lg`, `headline-lg`, `headline-lg-mobile`, `headline-md`, `headline-sm`, `title-md`, `body-lg/md/sm`, `label-md/sm` | `text-headline-sm` |

- تایپوگرافی با `--text-*--line-height` / `--letter-spacing` / `--font-weight`
  همراه است؛ `text-headline-sm` هم اندازه و هم وزن را می‌آورد.
- فونت: `Vazirmatn` (self-host، `@font-face` در `index.css`).
- آیتم‌های منو با `material-symbols-outlined`؛ اندازهٔ آیکون **باید** با
  کلاس صریح (`text-[20px]`) بیاید. آیکون تازه باید در مانیفست subset ثبت شود
  ([`ICONS.md`](./ICONS.md)) — قاعدهٔ عمومی آیکون در
  `@layer components` است تا utilityهای Tailwind بر آن بچربند.
- **متن روی پس‌زمینهٔ توکن:** روی `bg-primary` همیشه `text-primary-fg`
  (روشن: `#ffffff`، تاریک: `#0b1d15`). `text-primary` روی `bg-primary` یعنی همان
  رنگ روی همان رنگ → عنوان نامرئی (باگ تکرارشونده در تب فعال و دکمهٔ ذخیره).
  همین قاعده: `bg-error`/`bg-danger` → `text-on-error`/`text-white`،
  `bg-secondary` → `text-on-secondary`، `bg-primary/10` → `text-primary` (مجاز،
  چون پس‌زمینه شفاف است).
- **رنگ خام در کامپوننت ممنوع است.** استثناها فقط صفحات برند/اسپلش‌اند که
  CSS شان درون‌خطی و مستند است (`SplashPage.jsx`).
- تم تاریک با `[data-theme="dark"]`؛ اما صفحات پروتوتایپ فعلاً فقط روشن‌اند و
  نباید کلاس `dark:` جدید بدون بررسی اضافه شود.

## ۲) کامپوننت‌های مشترک (`shared/ui`)

| کامپوننت | props مهم |
| --- | --- |
| `Button` | `variant` (primary/secondary/outline/ghost/danger/danger-ghost)، `size`، `loading` |
| `Input`/`Field` | `invalid`، `label`, `htmlFor`, `required`, `error`, `hint` |
| `PhoneInput` | ورودی موبایل با انتخاب کشور/پیش‌شماره (جست‌وجودار): `defaultValue` (E.164، فقط seed اولیه)، `onChange(e164)`، `defaultCountry?`، `invalid`، `id`، `aria-label`، `className`/`inputClassName` |
| `Card`/`Badge`/`PageHeader` | ترکیب چیدمان و تیتر صفحه |
| `DataTable`/`Pagination` | `columns`, `rows`, `loading`, `empty`, `page`, `onChange` |
| `Modal`/`ConfirmDialog` | `open`, `onClose`, `footer`, `tone` |
| `EmptyState`/`ErrorState`/`Skeleton`/`Spinner` | حالت‌های چهارگانه |
| `Icon` | فونت Material Symbols (لیگاچر)؛ `name`، `size`، `filled`، `weight`، `title` — [`ICONS.md`](./ICONS.md) |
| `StaticImage` | تصویر ثابت با WebP/srcset؛ `src`، `alt`، `sizes`، `priority` (eager + `fetchPriority=high`)، `className` — فقط برای `/assets/img/*.jpg` که `npm run optimize:images` نسخه‌هایشان را ساخته است؛ آدرس دیگر (تصویر API) همان `<img>` ساده با lazy |

> **`StaticImage` و بهینه‌سازی تصویر:** `npm run optimize:images` با `sharp`
> نسخه‌های ۳۲۰/۶۴۰/۱۲۰۰ (و عرض اصلی اگر کوچک‌تر است) را می‌سازد و فهرست
> عرض‌های موجود را در `src/shared/ui/staticImageWidths.json` می‌نویسد؛
> کامپوننت فقط از همان عرض‌ها `srcset` می‌سازد تا هیچ‌وقت به فایل ناموجود
> اشاره نکند. خروجی‌ها (WebP و manifest) کامیت می‌شوند؛ بیلد/CI به `sharp`
> نیاز ندارد. تصاویر API (آپلود کاربر) نسخهٔ آماده ندارند و `srcset` نمی‌گیرند.

> **`Modal` و فوکوس:** `onClose` می‌تواند inline باشد (`onClose={() => setOpen(false)}`)؛
> `Modal` آن را در `ref` نگه می‌دارد. هرگز `onClose` را در وابستگی افکت چرخهٔ عمر
> نگذارید — با هر رندر والد افکت دوباره اجرا می‌شود، cleanup فوکوس را به عنصر قبلی
> برمی‌گرداند و کاربر بعد از هر کاراکتر از فیلد بیرون می‌افتد.

> **`PhoneInput` (موبایل بین‌المللی):** مقدار را به‌صورت E.164 (`+98…`/`+1…`)
> برمی‌گرداند؛ بک‌اند ایران را به `09…` نرمال می‌کند. کشور پیش‌فرض از
> `useDefaultCountry` (`shared/hooks`) با اولویت «ذخیرهٔ کاربر
> (`ifarm.phoneCountry`) → `/geo-country` → زبان مرورگر → ایران» می‌آید و
> انتخاب کاربر ذخیره می‌شود. چون `defaultValue` فقط یک‌بار seed می‌شود،
> فرمی که بعد از submit پاک می‌شود باید با `key={resetKey}` دوباره mount
> شود (الگوی `ContactPage`/`CompanyUsersPage`/`FarmUsersPage`/
> `FarmVetRequestPage`). اعتبارسنجی اسکیما با `isValidE164` از
> `core/utils/phoneCountries.js`. چیدمان داخلی همیشه LTR است (پیش‌شماره
> سمت چپ، شماره سمت راست) حتی در فارسی/RTL؛ فقط فهرست کشورها و جست‌وجوی آن
> هم‌جهت زبان فعال می‌مانند.

کامپوننت‌های **پوسته** در `app/layout` هستند (نه `shared`) چون به ناوبری
وابسته‌اند:

| کامپوننت | نقش | props |
| --- | --- | --- |
| `AppHeader` | **تنها هدر پروژه** — همهٔ پوسته‌ها (سایت، پنل نقش‌ها، ادمین، ورود) همین را رندر می‌کنند؛ تفاوت نقش فقط در متن برند است | `variant`, `panel`, `subtitle`, `pill`, `backTo`, `backLabelKey`, `searchLabel`, `accountIcon` |
| `AppSidebar` | **تنها سایدبار پروژه** — کادر ۲۴۰px دسکتاپ + گریدهای آیکونی | `groups`, `activeHref`, `userRoles` |
| `IconGrid` | گرید آیکونی سایدبار (گروه + آیتم فعال) | `title`, `items`, `activeHref` |
| `BottomNav` | نوبار شناور پایین با دایرهٔ آیتم فعال | `items` |
| `SITE_BOTTOM_NAV` | پنج آیتم ثابت «خانه/آگهی‌ها/خبرینو/نمایشگاه/خدمات» — **یکسان در همهٔ صفحات و همهٔ نقش‌ها** (طبق پروتوتایپ)؛ «خانه» همیشه به `/` می‌رود و داشبورد پنل از «خدمات» (`/more`) باز می‌شود | — |
| `PrerollPlayer` | پوستر/ویدئوی پیش‌رول صفحهٔ اصلی | — |

### گونه‌های `AppHeader`

| variant | اجزا | نمونه مسیر |
| --- | --- | --- |
| `default` | جستجو + اعلان + حساب | بیشتر صفحات (و همهٔ پنل‌های نقش) |
| `home` | اعلان (بدون جستجو) | `/` |
| `news` | جستجو + اعلان + نوار تب خبرینو | `/news` |
| `action` | بازگشت + ذخیره/اشتراک | `/product/:slug` |
| `action-basic` | بازگشت (بدون اعلان) | `/ads/new` |
| `simple` | برند + «بازگشت به خانه» | `/404` |
| `auth` | بستن + برند (بدون جستجو/اعلان/حساب) | `/login` |

گونه با `siteHeaderVariant(pathname)` در [`app/navigation/siteNav.js`](../src/app/navigation/siteNav.js)
انتخاب می‌شود؛ ارتفاع هر گونه در `SiteLayout` (`HEADER_HEIGHT`) تعریف شده
تا `padding-top` محتوا دقیق بماند.

**بازگشت از سایت به پنل مدیریت (`backTo`/`backLabelKey`):** ادمین/مدیر پنل
سایت ندارد (`panelKeyForRoles` ادمین را برنمی‌گرداند)، پس در «حالت مشاهدهٔ
سایت» سایدبار عمومی را می‌بیند و آیتم‌های مدیریت در دسترس نیستند. `SiteLayout`
برای این نقش‌ها `backTo="/admin"` می‌دهد و هدر یک دکمهٔ همیشه‌مرئی نشان
می‌دهد (دسکتاپ آیکون + متن، موبایل فقط آیکون با `aria-label`) تا از `/`،
`/ads` و `/services` یک کلیک به `/admin` برگردد. این دکمه در پوستهٔ ادمین
(`AdminLayout`) نمی‌آید چون آن‌جا از قبل داخل پنل هستیم.

**مودال‌های «جزئیات + ویرایش» پنل مدیریت (`AdminCompanyDetail`، `AdminFarmDetail`،
`AdminJobseekerDetail`):** مدیر باید همهٔ فیلدهایی را که کاربر در ثبت‌نام/پروفایل
پر کرده ببیند و در صورت نیاز اصلاح کند. الگو یکی است: دکمهٔ `admin:edit.action`
حالت خواندن را با یک `<form>` در همان مودال جایگزین می‌کند و `admin:edit.save`
می‌فرستد؛ بدنه‌ها همان DTO خودِ لایهٔ دامنه‌اند (`UpdateCompanyRequest`،
`FarmRequest` + `FarmProfileRequest`، `ResumeRequest`) تا قواعد اعتبارسنجی سرور
یکی بماند. ⚠️ فیلدهای فایل (`logoFileId`/`bannerFileId`/`fileId`) همیشه با مقدار
فعلی برگردانده می‌شوند؛ این مسیرها جایگزین‌اند و `null` تصویر/فایل را پاک می‌کند.
برای دامداری، `isActive` هم باید فرستاده شود چون پیش‌فرض `FarmRequest` `true`
است و ذخیرهٔ نام، دامداری غیرفعال را دوباره فعال می‌کرد.

⚠️ **هدر و سایدبار را در پوسته‌های تازه دوباره ننویسید.** `PanelLayout`،
`AdminLayout` و `AuthLayout` هم `AppHeader`/`AppSidebar` را رندر می‌کنند؛
قبلاً چهار هدر جدا بود و اصلاح آیکون/کنتراست در بعضی صفحات جا می‌ماند.
برند نقش را با `panel` (از `PANELS`) بدهید، نه با مارک‌آپ تازه. سایدبار از
`useRoleSidebar(panelKey?)` می‌آید و به **نقش** بسته است، نه به صفحه — پس در
همهٔ صفحات یک نقش (چه زیر `/company/*` و چه خبرینو/خدمات/پلن‌ها) یکی می‌ماند.

## ۳) چیدمان صفحه

- **دسکتاپ:** هدر ثابت ۶۴px + سایدبار ۲۵۶/۲۸۸px گرید آیکونی + محتوای سیال.
- **موبایل:** هدر ثابت + محتوا + نوبار شناور پایین (`bottom-4`)، فاصلهٔ پایین
  محتوا `pb-24` (صفحات با فرم بلند `pb-28`).
- **هیچ کشوی (drawer) موبایلی وجود ندارد** — این تصمیم آگاهانه و مطابق
  پروتوتایپ است.
- محتوای هر صفحه یک `main` است؛ کلاس `main` از `SiteLayout` می‌آید و صفحه
  نباید `pt-*` مخصوص هدر را تکرار کند.
- گرید محصول افقی فقط زیر `48rem` فعال است (`.product-grid-horizontal`).
- صفحهٔ «خدمات» (`MorePage`) با `useAuth` هماهنگ است: برای کاربر واردشده دکمهٔ «ورود / ثبت‌نام» پنهان می‌شود و کارت پروفایل نام/نقش را نشان می‌دهد. تب‌های فیلتر با state، بخش‌های `data-cat` را نشان/پنهان می‌کنند و «همه» همه را برمی‌گرداند.
- مودال `SignInPrompt`: در موبایل دو دکمهٔ عمودی هر دو `h-20` هستند؛ `flex-1` فقط از `sm` به بالا بیاید (در ستون فلکس ارتفاع را جمع می‌کند) و متن دکمهٔ اصلی `text-on-primary` باشد.

## ۴) قواعد CSS اختصاصی

| کلاس | جای تعریف | کاربرد |
| --- | --- | --- |
| `.material-symbols-outlined` | `@layer components` | آیکون پیش‌فرض ۲۴px؛ با `text-[20px]` بازنویسی می‌شود |
| `.no-scrollbar` | `@layer utilities` | پنهان‌کردن اسکرول‌بار نوارهای افقی |
| `.snap-x-mandatory` / `.snap-start` | `@layer utilities` | کاروسل‌های پروتوتایپ |
| `.product-grid-horizontal` | `@media (width < 48rem)` | گرید دو ردیفهٔ محصولات در موبایل |
| `.animate-fade-in` و … | `index.css` | انیمیشن‌های ورودی پروتوتایپ |

> **گرادیان:** Tailwind 4 گرادیان را در فضای `oklab` می‌سازد و رنگ میانی با
> پروتوتایپ (`sRGB`) فرق می‌کند. برای تطابق پیکسلی از `bg-linear-to-*/srgb`
> استفاده کن (مثل `bg-linear-to-t/srgb`).

## ۵) RTL و چندزبانگی

- `<html lang dir>` از `src/core/i18n/languages.json` ست می‌شود (پیش‌فرض
  `fa`/`rtl`)؛ **در کامپوننت `dir` دستی نگذار**. جزئیات: [I18N.md](./I18N.md).
- از ویژگی‌های منطقی استفاده کن: `ps-*`, `pe-*`, `ms-*`, `me-*`, `start-*`,
  `end-*`, `text-start`, `border-e`.
- `dir="ltr"` فقط برای ایمیل/توکن/کد و اعداد لاتین.
- آیکون‌های جهت‌دار با `rotate-180` معکوس می‌شوند؛ فلش «بازگشت» در هدر
  از `arrow_forward` استفاده می‌کند.
- متن UI از `t()` می‌آید (نه رشتهٔ خام)؛ کلاس‌ها نباید به طول متن فارسی وابسته
  باشند — دکمه/تب باید با متن بلندتر (انگلیسی/آلمانی) هم نشکند.
- `LanguageSwitcher` مشترک در `shared/ui` آماده است ولی تا پایان مهاجرت پوسته
  نصب نمی‌شود (شرط در [I18N.md](./I18N.md) §۶).

## ۶) دسترسی‌پذیری

- هر دکمه `type` صریح دارد؛ هر ورودی برچسب `htmlFor`/`id` متصل دارد.
- خطا با `role="alert"`، Toast موفق `role="status"`.
- مودال: `role="dialog"`, `aria-modal`, بستن با Escape، بازگشت فوکوس.
- آیکون‌های بدون متن، `aria-label` دارند (دکمه‌های هدر نمونه‌اند).
- فوکوس قابل مشاهده (`:focus-visible`) و کنتراست کافی.

## ۷) افزودن کامپوننت/توکن جدید

1. آیا در `shared/ui` مشابهش هست؟ اول گسترش بده.
2. اگر رنگ/اندازهٔ تازه لازم است، **اول توکن** را در `index.css` اضافه کن و
   بعد کلاس را استفاده کن.
3. props را حداقلی و مستند نگه دار؛ حالت hover/focus/disabled را تعریف کن.
4. RTL و موبایل را بررسی کن.
5. این سند را به‌روز کن.

## الگوی صفحهٔ نمایشگاه (`catalog/ExpoPage`)

صفحه‌های سنگین پروتوتایپ به ترکیب + کامپوننت تجزیه می‌شوند؛ نمونهٔ مرجع:

| فایل | نقش |
| --- | --- |
| `pages/ExpoPage.jsx` | فقط ترکیب (≈۴۰ خط): تب‌ها → فیلترها → ریل ویژه → گرید |
| `components/ExpoCategoryTabs.jsx` | نوار چسبان دسته‌بندی |
| `components/ExpoFilterChips.jsx` | چیپ‌های فیلتر سریع |
| `components/ExpoSpecialRail.jsx` | ریل افقی «محصولات ویژه» |
| `components/ExpoSpecialCard.jsx` | کارت ویژه با تم الماسی/طلایی |
| `components/ExpoProductCard.jsx` | کارت گرید با نشان اختیاری (الماسی/طلایی/تخفیف/جدید) |

قاعده‌ها: **هیچ داده‌ای در `constants.js` نمی‌ماند** (ADR-022)؛ آن فایل فقط
برچسب/آیکن/مسیر/تصویر جایگزین دارد و فهرست محصولات/نمایشگاه از
`/api/products` و `/api/expos` می‌آید. کارت‌ها فقط prop می‌گیرند و کلاس‌های
Tailwind عیناً حفظ می‌شوند تا `npm run parity` تغییر نکند؛ هر صفحهٔ بالای
۳۵۰ خط باید همین‌طور به `components/` تجزیه شود و از
`scripts/structure-baseline.json` حذف گردد.
## الگوی داشبورد مدیریت (`admin/AdminDashboardPage`)

همان الگوی نمایشگاه، برای صفحه‌های پنل:

| فایل | نقش |
| --- | --- |
| `pages/AdminDashboardPage.jsx` | ترکیب (≈۵۷ خط) |
| `components/AdminBreadcrumb.jsx` | مسیر راهنما — قابل استفاده در همهٔ صفحه‌های پنل |
| `components/AdminStatCard.jsx` | کارت KPI با `tone` (primary/secondary/success/error) |
| `components/AdminRevenueChart.jsx` | نمودار ستونی + راهنمای رنگ |
| `components/AdminPendingList.jsx` | فهرست درخواست‌های در انتظار با اکشن تأیید/مشاهده |
| `components/AdminQuickLinks.jsx` | شبکهٔ دسترسی سریع (با نشان اختیاری) |
| `components/AdminActivityFeed.jsx` | فید آخرین فعالیت‌ها |

`constants.js` این فیچر فقط `QUICK_LINKS` (ناوبری) و نقشه‌های رنگ
(`TONE_ICON`/`BADGE`) را دارد؛ `DASHBOARD_STATS`/`REVENUE_BARS`/`PENDING_ITEMS`/
`ACTIVITY_ITEMS`/`ADS_ROWS`/`PREROLL_*` **حذف شده‌اند** و از
`/api/admin/dashboard`، `/api/admin/finance/summary` و `/api/admin/pending-approvals`
می‌آیند (ADR-022). رنگ‌ها با نقشهٔ ثابت کلاس انتخاب می‌شوند تا Tailwind
کلاس‌های داینامیک را حذف نکند — رشتهٔ کلاس هرگز با clinic literal از داده
ساخته نشود.
## الگوی صفحهٔ محتوای پنل (`admin/AdminNewsPage`)

پروتوتایپ `admin/news.html` هفت بلوک کارتیِ هم‌شکل دارد؛ صفحه فقط ترکیب است و
هر بلوک کامپوننت خودش را دارد:

| فایل | نقش |
| --- | --- |
| `pages/AdminNewsPage.jsx` | ترکیب: مسیر راهنما → سرصفحه → هفت بلوک |
| `components/AdminContentBlock.jsx` | کارت بلوک + `AdminContentTable` + `StatusPill` + `TitleCell` + `AdminContentPager` |
| `components/AdminContentForm.jsx` | `AdminFormField`، `AdminTextInput`، `AdminTextarea`، `AdminSelect`، `AdminImagePicker` (آپلود فوری با `filesApi`) |
| `components/AdminStoriesBlock.jsx` | استوری: فهرست + افزودن + غیرفعال‌سازی |
| `components/AdminBannerBlock.jsx` | بنر یک جایگاه (`home_top`/`home_middle`) با بازه و شمارش معکوس |
| `components/AdminVipBlock.jsx` | ویژه‌ها — خواندنی از `/api/providers` |
| `components/AdminCafeBlock.jsx` | کافه‌خبر: ویدئو + تغییر انتشار |
| `components/AdminArticlesBlock.jsx` | اخبار: فهرست صفحه‌بندی‌شده + نوشتن خبر + تغییر وضعیت |
| `components/AdminCoursesBlock.jsx` | دوره‌ها: افزودن + تغییر انتشار (دورهٔ بدون درس قفل است) |

قاعده: در این صفحه دکمهٔ بدون معادل API ساخته نمی‌شود؛ اگر پروتوتایپ اکشنی
دارد که بک‌اند پشتیبانی نمی‌کند، به‌جای دکمهٔ بی‌اثر پیوند به صفحهٔ مدیریت
مرتبط (مثل `/admin/services`) گذاشته می‌شود و در `PARITY.md` ثبت می‌گردد.

## الگوی فهرست + جزئیات (`admin/AdminTicketsPage`)

فهرست‌های پنل با `AdminListScaffold` → `AdminTable` ساخته می‌شوند و اکنون
`onRowClick` دارند: ردیف با کلیک، `Enter` و `Space` باز می‌شود (کلیک‌تنها برای
کیبورد کافی نیست). صفحهٔ تیکت‌ها با همین prop جزئیات را باز می‌کند:

| فایل | نقش |
| --- | --- |
| `pages/AdminTicketsPage.jsx` | فیلتر وضعیت + جدول + بازکردن جزئیات |
| `components/AdminTicketDetail.jsx` | رشتهٔ پرسش/پاسخ، پاسخ مدیر، تغییر وضعیت |

- مسیرها: `GET /tickets` (فهرست، `tickets.manage`)، `GET /tickets/{id}`،
  `POST /tickets/{id}/replies`، `PATCH /tickets/{id}/status?status=…`.
- وضعیت‌ها دقیقاً `TicketStatuses` سرورند: `open | pending | resolved | closed`؛
  هر مقدار دیگری فیلتر را خالی می‌کند (باگ پیشین: `in_progress`/`answered`).
- تغییر وضعیت در query می‌رود، نه بدنه (تفاوت عمدی با درخواست خدمت).
- **هویت صاحب تیکت:** ستون «کاربر» در جدول و بلوک هویت در جزئیات از
  `userFullName`/`userMobile` می‌آید. سرور این دو را فقط برای بینندهٔ دارای
  `tickets.manage` پر می‌کند؛ مقدار خالی با `tickets.unknownUser` نمایش داده
  می‌شود و موبایل همیشه `dir="ltr"` است (شمارهٔ فارسی/عربی رندر نمی‌شود).
  شماره در جزئیات پیوند `tel:` دارد تا پاسخ‌دادن سریع‌تر باشد.

### همان الگو در شرکت‌ها، خدمات‌دهندگان و دامداری‌ها

| صفحه | مودال | تغییر وضعیت |
| --- | --- | --- |
| `AdminCompaniesPage` | `AdminCompanyDetail` | `PATCH /companies/{id}/status` — بدنه `{ status }`: `active` یا `suspended` |
| `AdminServicesPage` | `AdminProviderDetail` | `PATCH /providers/{id}/verification` — بدنه `{ isVerified }` |
| `AdminFarmsPage` (`/admin/farms`) | `AdminFarmDetail` | `PATCH /farms/{id}/status?isActive=` |

- هر سه جدول ستون «عملیات» با دکمهٔ «مشاهده» دارند؛ کلیک‌تنها روی ردیف
  کشف‌شدنی نیست (همان قاعدهٔ `onRowClick` + `Enter`/`Space`).
- شرکت: `active` یعنی تأییدشده و `suspended` یعنی غیرفعال؛ وضعیت در **بدنه**
  می‌رود، نه query (تفاوت عمدی با دامداری).
- خدمات‌دهنده: تنها پرچم موجود `IsVerified` است (ستون active جدا ندارد)؛ فهرست
  عمومی `/services` با `verifiedOnly` درخواست می‌شود، پس «لغو تأیید» یعنی خروج
  از فهرست عمومی، نه حذف حساب.
- دامداری: `isActive` در **query** می‌رود؛ غیرفعال‌سازی داده را پاک نمی‌کند
  (دام، اعضا و گزارش‌ها می‌مانند) و دامداری از `directory` و آمار سایت خارج می‌شود.
- ⚠️ `/admin/livestocks` فهرست «دام» (تک‌تک حیوانات) است، نه دامداری. برچسب منو
  به «دام‌ها» (`nav.livestock`) اصلاح شد و دامداری‌ها صفحهٔ جداگانهٔ `/admin/farms`
  دارند؛ پیش‌تر برچسب «دامداری‌ها» روی فهرست دام‌ها بود و مدیر نمی‌توانست
  دامداری را پیدا کند.

### تکمیل شش صفحهٔ باقی‌ماندهٔ پنل (دام، آگهی، آگهی استخدام، فاکتور، شکایت، صف بازبینی)

ممیزی `npm run audit:admin` شش صفحه را «داده دارد ولی هیچ عملیاتی روی ردیف
ندارد» گزارش کرد. همه اکنون همان الگوی بالا را دارند؛ هیچ اندپوینت تازه‌ای
لازم نبود — هر تصمیم روی قرارداد موجود همان دامنه سوار است:

| صفحه | مودال | منبع داده | عملیات |
| --- | --- | --- | --- |
| `AdminLivestocksPage` | `AdminLivestockDetail` | ردیف `GET /livestock` | `PUT /livestock/{id}` (بدنه `AnimalRequest`) |
| `AdminJobsPage` | `AdminJobDetail` | ردیف `GET /jobs` | `PATCH /jobs/{id}/status?status=` |
| `AdminAdsPage` | `AdminAdDetail` | ردیف `GET /ads` | `PATCH /ads/{id}/moderation` — بدنه `{ status, isFeatured }` |
| `AdminInvoicesPage` | `AdminInvoiceDetail` | ردیف `GET /billing/invoices` | `PATCH /billing/invoices/{id}/pay` |
| `AdminComplaintsPage` | `AdminComplaintDetail` | ردیف `GET /complaints` | `PATCH /complaints/{id}/status?status=` |
| `AdminPendingPage` | `AdminPendingDetail` | ردیف `GET /admin/pending-approvals/{type}` | تصمیم مستقیم per type (جدول زیر) |

- **داده از ردیف، نه از مسیر جزئیات:** `GET /jobs/{id}` و `GET /ads/{id}` هر دو
  شمارندهٔ «بازدید» را بالا می‌برند؛ بازکردن مودال توسط مدیر نباید آمار کاربران
  را مصنوعی کند. `JobDto`/`AdDto` در فهرست همهٔ فیلدها را دارند.
- **دام:** ویرایش با `PUT /livestock/{id}` است و `FarmAccess.RequireWriteAsync`
  مجوز `farms.manage` را می‌پذیرد؛ یعنی مدیر رکورد دام هر دامداری را اصلاح
  می‌کند و کاربر عادی همچنان فقط دام خودش را. `gender`/`birthDate`/`weightKg`
  خالی به `null` تبدیل می‌شوند (رشتهٔ خالی برای `species` خطای اعتبارسنجی است).
- **آگهی:** `isFeatured` همیشه در بدنه فرستاده می‌شود؛ فرستادننش یعنی آگهی
  ویژه از حالت ویژه خارج می‌شود.
- **فاکتور:** دکمهٔ «ثبت پرداخت» فقط برای وضعیت `issued` رندر می‌شود؛ برای
  `paid`/`void` سرور خطای دامنه می‌دهد.
- **صف بازبینی (`AdminPendingDetail`):** ردیف فقط `{ type, id, title,
  ownerName, createdAt }` دارد، پس تصمیم از همان مسیر تأیید/ردی صدا زده می‌شود
  که صفحهٔ همان دامنه استفاده می‌کند: `companies` → `PATCH /companies/{id}/status`
  (`active`/`suspended`)، `jobs` → `published`/`closed`، `products` →
  `published`/`archived`، `reviews` → `PATCH /reviews/{id}/moderation`
  (`approved`/`rejected`)، `ad-requests` → `PATCH /ad-requests/{id}/decision`
  (`accepted`/`rejected`). برای `ads` و `tickets` تصمیم سریع ساخته نشد (تصمیم
  آگهی به `isFeatured` نیاز دارد و تیکت به پاسخ مدیر) و به‌جایش میان‌بر «رفتن به
  بخش بررسی» هست.
- `AdminDetailRows` (`components/AdminDetailRows.jsx`) همان جفت برچسب/مقدار
  مشترک است: `<dl>` واقعی می‌سازد تا صفحه‌خوان معنا بگیرد و ممیزی خودکار
  (`dt` شمار) فیلدها را بشمارد.

## الگوی تنظیمات سایت (`admin/AdminSiteSettingsPage`)

صفحهٔ `/admin/settings` دو بلوک مستقل دارد و هر دو از همان تنظیمات singleton
می‌خوانند:

| بخش | کنترل | قاعده |
| --- | --- | --- |
| زبان‌های فعال | چک‌باکس چندتایی از `selectableLanguages()` | آخرین زبان فعال قابل برداشتن نیست؛ خروجی ذخیره به ترتیب رجیستری مرتب می‌شود |
| زبان پیش‌فرض | رادیو از میان زبان‌های **انتخاب‌شده** | حذف زبان پیش‌فرض، اولین زبان باقی‌مانده را پیش‌فرض می‌کند؛ ذخیره فقط وقتی مجاز است که پیش‌فرض فعال باشد |
| کشورهای مجاز | جست‌وجو + چک‌باکس + «انتخاب نتایج» + «پاک کردن» | خالی ⇒ همهٔ کشورها؛ `PhoneInput` فقط همین فهرست را نشان می‌دهد |

- فرم بدون `useEffect` مقداردهی می‌شود: `useState` با initializer و remount
  با `key` مشتق از `languages|countries`؛ این با خط `react-hooks/set-state-in-effect`
  سازگار است.
- ذخیره با `useSaveAdminSiteSettings` انجام می‌شود و سه کوئری
  `admin.siteSettings`، `admin.settings` و `site.config` را invalidate می‌کند تا
  هدر/سوییچ زبان بلافاصله هم‌تراز شود.
- متن‌ها در namespace `admin` زیر `siteSettings.*` هستند؛ پیام موفقیت از
  پاسخ سرور (`site.settings.saved`) می‌آید.
- مسیر فایل‌های ترجمه (`src/core/i18n/locales/<code>/` و رجیستری
  `src/core/i18n/languages.json`) هم در بلوک زبان‌ها به ادمین نشان داده
  می‌شود؛ افزودن زبان فقط با کپی پوشه و ثبت کد در رجیستری انجام می‌شود
  (`I18N.md` §۵).

## تکمیل C5 — صفحه‌های پروتوتایپ به ترکیب رسیدند

همهٔ صفحه‌های سنگین (بیش از ۳۵۰ خط) اکنون به `components/` تجزیه شده‌اند و
`front/scripts/structure-baseline.json` **خالی** است (۰ صفحه، ۰ یادداشت).

| صفحه | قبل | بعد | کامپوننت‌ها |
| --- | --- | --- | --- |
| `catalog/CompanyProfilePage` | ۹۱۴ | ۳۶ | ۸ |
| `catalog/LivestockProfilePage` | ۷۴۰ | ۳۶ | ۸ |
| `catalog/ProductPage` | ۶۷۶ | ۵۵ | ۹ |
| `news/NewsHubPage` | ۷۳۱ | ۲۳ | ۷ |
| `ads/AdsPage` | ۵۱۲ | ۴۵ | ۴ |
| `services/ServicesPage` | ۴۶۴ | ۳۲ | ۴ |
| `jobs/JobsPage` | ۴۵۹ | ۳۲ | ۴ |
| `catalog/ExpoPage` | ۳۷۹ | ۴۳ | ۴ |
| `admin/AdminDashboardPage` | ۳۵۹ | ۵۷ | ۶ |
| `admin/AdminAdsPage` | ۳۵۹ | ۵۶ | ۴ |

**روش برش مکانیکی** (برای صفحه‌های چندتبی): مرزهای `^<section` یا `id="tab-…"`
را با شمارهٔ خط پیدا کن، هر بازه را در یک فایل با هدر + `export default` بنویس،
و صفحه را به فراخوانی ترتیبی کامپوننت‌ها تبدیل کن. مزیت: هیچ JSX دستی بازنویسی
نمی‌شود و ظاهر بیت‌به‌بیت حفظ می‌ماند.

⚠️ فرم‌ها هنگام برش باید به کامپوننت جدا با `schemas/` (zod + `shared/forms/useZodForm`)
منتقل شوند؛ نمونهٔ مرجع: `catalog/schemas/livestockSchemas.js` +
`components/LivestockCooperationForm.jsx`.
## الگوی سازندهٔ چک‌لیست محصول (`company/CompanyChecklistNewPage`)

چک‌لیست شرکت همیشه به یک **محصول** وصل است؛ پس ترتیب فرم اجباری است:
۱) انتخاب محصول + عنوان، ۲) سوال‌ها. اگر شرکت هنوز محصولی ندارد، فرم به
`/company/products/new` هدایت می‌کند و دکمهٔ ثبت غیرفعال می‌ماند.

| نوع سوال | سازنده (شرکت) | پرکننده (اپراتور دامداری) |
| --- | --- | --- |
| `yesno` | فقط متن سوال | دو دکمهٔ بله/خیر |
| `single` | متن + حداقل ۲ پاسخ | انتخاب یکی از پاسخ‌ها |
| `multi` | متن + حداقل ۲ پاسخ | چندانتخابی (چک‌باکس) |
| `number` | فقط متن سوال | ورودی عددی |
| `text` | فقط متن سوال | textarea |

- منبع مشترک برچسب/آیکون/قواعد: `shared/checklist/questionTypes.js` — همان کلیدها
  در `ChecklistItemTypes` بک‌اند. کلید تازه یا تغییر نام = شکستن قرارداد API.
- کارت سوال در `company/components/ChecklistQuestionEditor.jsx` و ورودی پاسخ در
  `checklist/components/ChecklistAnswerInput.jsx` است؛ صفحه‌ها فقط وضعیت را
  نگه می‌دارند (سقف ۳۵۰ خط ساختار فیچر).
- اعتبارسنجی سمت فرم: `company/schemas/checklistFormSchema.js` (zod) و سمت سرور:
  `ChecklistItem.Create` + `SubmitChecklistRunUseCase` — هر دو باید هم‌خوان بمانند.
- شرکت سازنده مجوز `checklist-runs.write` ندارد؛ در فهرست شرکت فقط وضعیت
  «در دسترس اپراتور» نمایش داده می‌شود و پر کردن از `/checklist` توسط نقش
  `farm` انجام می‌شود.

## الگوی رهگیری دستگاه و اکشن روی پاسخ (`checklist` / `company`)

- **انتخاب دامداری:** `/checklist` دامداری‌های کاربر (`/api/farms`) را در
  `<select>` نشان می‌دهد و `farmId` را در URL نگه می‌دارد؛ شروع اجرا آن را در
  `POST /api/checklists/{id}/runs` می‌فرستد. بدون دامداری، اجرای چک‌لیست
  محصول مسدود است (`run.farmRequired*`). فهرست چک‌لیست‌ها فقط قالب‌های مجاز
  (محصول با `ProductDocAccess` تأییدشده) را برمی‌گرداند — گیت سمت سرور است.
- **گزارش و چاپ:** `/checklist/result?run=` از `GET /api/checklists/runs/{runId}`
  می‌خواند و خلاصه (دستگاه/دامداری/پرکننده/موارد)، پاسخ‌های مرتب و لاگ اکشن‌ها
  را نشان می‌دهد؛ «چاپ / PDF» فقط `window.print()` است و دکمه‌ها `print:hidden`.
- **تاریخچهٔ دامداری:** `/checklist/history?farmId=` از
  `/api/farms/{id}/checklist-runs` می‌خواند. دامنهٔ مشاهده (`managers|members`)
  با `PUT /api/farms/{id}/checklist-history-scope` ذخیره می‌شود و فقط مالک/مدیر
  (پاسخ `canManageVisibility`) دکمهٔ تغییر می‌بیند؛ پرکننده در «اجراهای من» هم
  فقط اجراهای خودش را می‌بیند.
- **جزئیات و اکشن شرکت:** `/company/checklists/:id` فهرست سوال‌ها را با دکمهٔ
  «تعریف اکشن» نشان می‌دهد. مودال
  `company/components/CompanyChecklistActionRulesModal.jsx` برای هر پاسخ
  (بله/خیر یا هر گزینه) کارت جدا دارد: فعال‌سازی، گیرنده‌ها (مدیر شرکت /
  مدیران دامداری)، شماره‌های آزاد (حداکثر ۵ عدد، پیامک) و متن دلخواه. ذخیره،
  قواعد همان سوال را کامل جایگزین می‌کند (`PUT .../items/{itemId}/action-rules`).
- **نتایج شرکت:** `/company/checklists/:id/results` خلاصهٔ اجراها را با
  فیلتر دامداری نشان می‌دهد و CSV سازگار با Excel فارسی (BOM + سرستون‌های
  ترجمه‌شده) می‌سازد؛ هر ردیف به گزارش تفصیلی همان اجرا لینک دارد.
- ⚠️ پیامک تا اتصال پنل پیامکی در صف می‌ماند (`queued` +
  `provider-not-configured`)؛ اعلان درون‌برنامه‌ای همان لحظه `sent` می‌شود.
  متن‌های UI این بخش در نیم‌فضای `checklist` و `company` (کلیدهای
  `history.*`, `result.*`, `detail.rules.*`, `results.*`) هستند.

## الگوی ناوبری خبرینو (۲۰۲۶-۱۲-۰۵)

- **نوار تب مشترک — `news/components/NewsTopTabs.jsx`:** چهار صفحهٔ
  `/news/vip`، `/news/cafe`، `/news/news` و `/news/education` همگی از یک
  کامپوننت و از ثابت `NEWS_TOP_TABS` (در `news/constants.js`) رندر می‌شوند.
  - ⚠️ پیش‌تر سه صفحه آرایهٔ تب محلی جدا داشتند و `NewsVipPage` از ثابت مشترک
    استفاده می‌کرد که فقط سه تب داشت و «اخبار» را به `/news` (هاب) می‌برد؛
    نتیجه‌اش واگرایی نام و مقصد تب بین صفحه‌ها بود. با یک منبع، این واگرایی
    ساختاراً ممکن نیست.
  - هر تب `inline-flex items-center justify-center text-center` است؛ فقط `px-4`
    باعث می‌شد برچسب کوتاه در ارتفاع قرص وسط‌چین دیده نشود.
  - نوار با `nav[aria-label]` برچسب‌گذاری می‌شود (`news.tabs.barAria`).
- **ریل «ویژه‌ها و برترین تأمین‌کنندگان» — `news/components/NewsVipRail.jsx`:**
  سقف `RAIL_TAKE = 5` کارت. در `md` به بالا چیدمان گرید است
  (`md:grid md:grid-cols-3 lg:grid-cols-5` با `md:overflow-x-visible`) و در
  موبایل ریل کشیدنی با snap می‌ماند؛ «مشاهده همه» تنها راه دیدن بقیه است و به
  `/news/vip` می‌رود. کارت‌های اسکلتون هم به همان ۵ تنظیم شده‌اند تا ارتفاع
  صفحه قبل و بعد از بارگذاری یکسان بماند.
- **سرفصل‌های دوره — `news/pages/NewsCoursePage.jsx`:** هر درس یک
  `button[aria-expanded][aria-controls]` + پنل بازشونده است (نه `<li>` ایستا).
  داخل پنل: توضیح درس و در صورت وجود `lesson.videoUrl` یک
  `<video controls preload="none" playsInline>` با `poster`.
  - `preload="none"`: در فهرستی با ده درس، بارگذاری هم‌زمان همهٔ ویدئوها
    پهنای باند موبایل را می‌بلعد.
  - دو حالت صادقانه: بدون آدرس → «ویدئوی این سرفصل هنوز منتشر نشده است»؛
    خطای بارگذاری (`onError`) → پیام جدا. هیچ‌کدام جای خالی نمی‌گذارند.
- **پنل سرفصل در ادمین — `admin/components/AdminCoursesBlock.jsx`:** دکمهٔ
  «سرفصل‌ها» مودالی باز می‌کند که درس‌های موجود (با نشان «با ویدئو»/«بدون
  ویدئو») و فرم افزودن درس با فیلد آدرس ویدئو را دارد؛ از
  `POST /api/courses/{id}/lessons` با مجوز `education.manage` استفاده می‌کند.
  - دوره‌ای که باز شده از `courses` **بازخوانده** می‌شود
    (`liveLessonCourse`)، نه از snapshot لحظهٔ کلیک؛ وگرنه شمار درس و
    `orderIndex` بعد از هر افزودن کهنه می‌ماند.
- ⚠️ **رفع باگ ابطال کش:** `useRefreshContent` فقط `content.all`
  (`['content']`) را باطل می‌کرد، ولی کلید دوره‌ها و ویدئوها با
  `listKey('courses'|'videos')` ریشهٔ `['courses']`/`['videos']` دارند. پس
  افزودن دوره/ویدئو/سرفصل موفق بود و توست سبز می‌گرفت، اما فهرست تا رفرش دستی
  تازه نمی‌شد. حالا هر دو پیشوند هم باطل می‌شوند.
- ⚠️ **این‌ترپولیشن:** پروژه از سینتکس `{{var}}` استفاده می‌کند
  (مثلاً `units.minutes = "{{count}} دقیقه"`). نوشتن `{count}` باعث می‌شود
  کلید خام روی صفحه دیده شود. همچنین `count` در i18next کلید تکثر است؛ برای
  متن‌های بدون جمع‌بند از نام متغیر دیگر استفاده کن.

- پروفایل ارائه‌دهنده: نمای ویرایش (`ProviderProfile`) و نمای خواندنی (`ProviderProfileView`) هر دو کارت `ProviderProfileCompletion` را نشان می‌دهند.

- اسپلش صفحهٔ اول/خبرینو: SplashGate حداقل ۳ ثانیه نمایش داده می‌شود و تا آماده‌شدن دادهٔ خانه ادامه می‌یابد.


## نشانگر اعلان منوی پنل

- شمارنده‌ها از GET /api/panel/badges و نگاشت pp/navigation/panelBadges.js می‌آیند.
- IconGrid نشانگر عددی کوچک را فقط برای مقدار مثبت رندر می‌کند؛ مقدار صفر یعنی عدم رندر.
- آیتم‌های چت/اعلان از شمارنده‌های عمومی chat و 
otifications استفاده می‌کنند.


### چرخهٔ کاهش/افزایش نشانگر

- مرجع شمارنده سرور است (GET /api/panel/badges).
- برای خواندن اعلان/چت کاهش خوش‌بینانه با usePanelBadgeSync انجام می‌شود و در خطا rollback می‌گردد.
- هر mutation موفق با usePanelBadgeAutoRefresh شمارنده‌ها را دوباره از سرور دریافت می‌کند.
- تعداد صفر یعنی حذف نشانگر؛ مقدار منفی ذخیره نمی‌شود و سقف نمایش +۹۹ است.
- باز کردن صفحه بدون اقدام، شمارنده را تغییر نمی‌دهد.


### پروفایل کارجو

- /jobseeker/profile نمایش پروفایل و رزومه با دکمهٔ ویرایش است.
- /jobseeker/profile/edit فرم ویرایش/ذخیره با PUT /resumes/mine است.
- آیتم «رزومه من» از منو حذف شده و آیتم «پروفایل» به حالت نمایشی می‌رود.


### فرم کامل پروفایل کارجو

- اطلاعات شخصی، استان/شهر، معرفی، سوابق کاری متعدد، مدارک تحصیلی متعدد، مهارت‌ها، گواهینامه‌ها، فایل PDF و دسترس‌پذیری در /jobseeker/profile/edit ویرایش می‌شوند.
- حالت نمایش /jobseeker/profile همهٔ همین بخش‌ها را با دکمهٔ ویرایش نشان می‌دهد.


### تاریخ تولد و استان سابقهٔ کاری

- تاریخ تولد کارجو با JalaliDateInput (تقویم شمسی) انتخاب و به ISO میلادی تبدیل می‌شود.
- استان هر سابقهٔ کاری از فهرست استان‌های سایت (/provinces) به‌صورت dropdown انتخاب می‌شود.


### شناسهٔ لاتین محصول

- فیلد slug در فرم محصول نمایش داده می‌شود اما اختیاری است.
- اگر خالی بماند، از عنوان یا یک شناسهٔ خودکار ساخته می‌شود؛ ورودی دستی باید ۳ تا ۲۰۰ کاراکتر و فقط -z0-9- باشد.


### کارت درخواست محصول

- کارت جمع‌شده فقط محصول، متقاضی، نوع درخواست، وضعیت و تاریخ را نشان می‌دهد.
- با «اطلاعات بیشتر» جزئیات تماس، آدرس، نقش‌ها، شناسه و لینک پروفایل متقاضی باز می‌شود؛ اقلام عملیاتی فقط در حالت بازشده دیده می‌شوند.


### محصول: واحد و آپلود مستند

- واحد محصول از کاتالوگ product-unit (لوکاپ ادمین) به‌صورت dropdown انتخاب می‌شود.
- آپلود مستند/ویدئو درصد پیشرفت و وضعیت «در حال بارگذاری» را نشان می‌دهد.
- در ویرایش محصول، دکمهٔ ذخیره در بالای صفحه نیز فرم را ارسال می‌کند.

- در ویرایش محصول، دکمهٔ ذخیرهٔ بالای صفحه از آیکون پشتیبانی‌شدهٔ check استفاده می‌کند و فرم را با orm=product-form ارسال می‌کند.


### مودال جزئیات درخواست محصول

- «اطلاعات بیشتر» کارت درخواست، مودال جزئیات را باز می‌کند.
- مودال شامل اطلاعات محصول، اطلاعات کامل متقاضی، لینک پروفایل و مسیر وضعیت در انتظار → خوانده‌شده → رسیدگی‌شده → بسته است.
- انتقال وضعیت از همان مودال انجام می‌شود.
- دکمهٔ ذخیرهٔ بالای ویرایش محصول از SVG داخلی استفاده می‌کند تا مستقل از فونت آیکون نمایش داده شود.


### جدول محصولات شرکت

- ستون «دسته» از کاتالوگ `product` (لوکاپ ادمین) به نام فارسی نگاشت می‌شود.
- لینک «مشاهدهٔ پروفایل متقاضی» در مودال با `target="_blank"` و `rel="noopener noreferrer"` در تب جدید باز می‌شود.

- هدر پنل و صفحات شرکت از یک کوئری مشترک /companies/mine استفاده می‌کنند؛ یک شرکت برای هر مالک تضمین شده است.


### مودال درخواست محصول — هویت متقاضی

- مودال برای متقاضی شرکت، اطلاعات عمومی شرکت، تماس و موقعیت مکانی را نشان می‌دهد.
- برای متقاضی دامداری، پروفایل دامداری باز می‌شود.
- برای درخواست ثبت‌شده توسط خود شرکت، لینک پروفایل نمایش داده نمی‌شود و پیام «درخواست توسط خود شرکت ثبت شده» می‌آید.


### ویرایش و انتشار چک‌لیست

- در فهرست چک‌لیست‌ها دکمه‌های ویرایش، انتشار و بازگشت به پیش‌نویس وجود دارد.
- ویرایشگر چک‌لیست در /company/checklists/{id}/edit عنوان، تناوب و سوال‌ها را با یک ذخیره به‌روزرسانی می‌کند.
- سوال‌های چک‌لیست منتشرشده قفل هستند تا پاسخ‌های ثبت‌شده خراب نشوند.


### کارت تیکت پشتیبانی

- تیکت‌ها به‌صورت کارت در شبکهٔ ۱/۲ ستونه نمایش داده می‌شوند و تب‌های همه/باز/در انتظار/حل‌شده/بسته تعداد هر وضعیت را نشان می‌دهند.
- ویرایش تیکت فقط در وضعیت «در انتظار» از داخل کارت قابل انجام است.


### کارت درخواست دسترسی مستندات

- تب «همه» اول و سپس در انتظار/تأییدشده/ردشده نمایش داده می‌شود.
- کارت‌ها در شبکهٔ ۱/۲ ستونه با محصول، متقاضی و وضعیت؛ «اطلاعات بیشتر» مودال جزئیات محصول/متقاضی و لینک پروفایل را باز می‌کند.
- تأیید/رد از داخل مودال انجام می‌شود.


### طرح‌های درخواست تبلیغات

- هر شش طرح دکمهٔ انتخاب دارند؛ طرح «محصولات ویژه در فروشگاه» فقط برای شرکت نمایش داده می‌شود.
- سوابق درخواست‌ها در پایین صفحه به‌صورت کارت دوستونه نمایش داده می‌شوند.
- مودال سابقه برای درخواست در انتظار حالت ویرایش دارد.


### مودال ثبت درخواست تبلیغات

- کارت‌های طرح با پس‌زمینهٔ آبی‌خاکستری کم‌رنگ و دکمهٔ انتخاب نمایش داده می‌شوند.
- با انتخاب هر طرح، فرم مدت/مشخصات در مودال باز می‌شود و ثبت از همان مودال انجام می‌شود.
- سوابق درخواست‌ها در کادر جداگانه‌ای پایین صفحه و در شبکهٔ دوستونه قرار دارند.
