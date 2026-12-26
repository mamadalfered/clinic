# آیکون‌ها و فونت Material Symbols

آیکون‌های رابط با فونت متغیر **Material Symbols Outlined** و لیگاچر نام‌ها
رندر می‌شوند (`<span className="material-symbols-outlined">search</span>` یا
`<Icon name="search" />`). فونت کامل ۵٬۹۱۲ گلیف و **۳٫۴ مگابایت** است؛ به همین
دلیل نسخهٔ **subset** با فقط آیکون‌های مصرف‌شده ساخته می‌شود.

| فایل | نقش |
| --- | --- |
| `public/assets/fonts/material-symbols-outlined.woff2` | خروجی subset (~۱۷۵KB) — همین در باندل می‌رود |
| `scripts/fonts/material-symbols-outlined.full.woff2` | فونت کامل — فقط ورودی ساخت subset |
| `src/shared/ui/icon-names.txt` | مانیفست نام‌ها — منبع subset و اعتبارسنجی فرم بنر |
| `scripts/check-icons.mjs` | هم‌گامی کد ↔ مانیفست (`npm run check:icons`) |
| `scripts/subset-icons.py` | ساخت subset از مانیفست (`npm run icons:subset`) |

## افزودن یا تغییر آیکون

1. آیکون را عادی در کد استفاده کن (`<Icon name="…" />` یا متن اسپن).
2. مانیفست را به‌روز کن: `npm run icons:update` (اسکریپت خودش همهٔ فایل‌ها را
   اسکن می‌کند؛ دستی ویرایش نکن).
3. فونت را باز بساز: `npm run icons:subset` (نیازمند `pip install fonttools brotli`).
4. `npm run check && npm run build` و یک صفحه را چشمی ببین.

اگر مرحلهٔ ۲ و ۳ انجام نشود، `check:icons` در CI شکست می‌خورد — عمدی است؛
بدون آن آیکون تازه به‌صورت **متن لاتین** (مثل `search`) دیده می‌شد.

## چه چیزهایی اسکن می‌شود

`check-icons.mjs` این الگوها را در `src/**/*.{js,jsx,json}` پیدا می‌کند:

- متن ثابت یا نتیجهٔ شرطی داخل اسپن `material-symbols-outlined`؛
- propهایی مثل `icon="…"`، `emptyIcon="…"`، `accountIcon="…"`؛
- فیلدهای شیء با نام `icon`/`trendIcon`/`iconName` و مانند آن؛
- `<Icon name="…" />` با ترجمهٔ `ALIASES` در `src/shared/ui/Icon.jsx`؛
- نگاشت‌های ثابت مثل `EMPLOYMENT_TYPE_ICONS = { … }`.

نام‌هایی که کاربر/دیتابیس می‌دهد باید محدود شوند. نمونه: آیکون بنر در پنل
ادمین با همان مانیفست اعتبارسنجی می‌شود (`contentSchemas.js` + datalist)؛
مقدار خارج از فهرست، خطای فرم می‌گیرد.

## چرا subset با نام‌ها و نه `--text`

در این فونت، GSUB هر نام آیکون (حروف لاتین) را به گلیف مقصد نگاشت می‌کند و
چند نام قدیمی به گلیف تغییرنام‌یافته اشاره دارند (مثلاً `location_on` →
`place`، `business` → `domain`). پس گلیف مقصد باید صریح نگه داشته شود؛
`pyftsubset --text` به‌تنهایی یا کل فونت را از طریق closure نگه می‌دارد یا
لیگاچر را حذف می‌کند. اسکریپت `subset-icons.py`:

1. لیگاچرهای GSUB را باز می‌کند (شامل `ExtensionSubst`) و مقصد هر نام را
   پیدا می‌کند؛
2. گلیف‌های حروف لازم + گلیف مقصد را نگه می‌دارد، بدون `layout_closure`؛
3. خروجی را بازبینی می‌کند: نگاشت نام‌ها، یکسانی شکل گلیف با فونت اصلی،
   محورهای متغیر (`FILL/GRAD/opsz/wght`) و دلتای `FILL` هر گلیف.

## بارگذاری

- `index.html` فونت را با `rel="preload"` می‌گیرد تا انتظار
  `font-display: block` کوتاه شود.
- `font-display: block` عمدی است: با `swap`، نام لاتین آیکون تا بارگذاری
  فونت دیده می‌شد.
- `FILL` برای آیکون پُر (`filled`) و `wght` برای ضخامت در `font-variation-settings`
  تنظیم می‌شوند؛ subset هر دو را نگه می‌دارد.
