# لایهٔ API و داده

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

> **وضعیت (موج W0/A8/B9–B14 — بسته):** گارد «بدون دادهٔ درون‌خطی» نسخهٔ ۲ است:
> همهٔ فایل‌های فیچر را می‌بیند و بدهی را با خط پایهٔ
> `scripts/static-data-baseline.json` می‌سنجد. از پایان B14 خط پایه **خالی** است و
> گارد هر سطر تازه را می‌شکند (سقف هر فایل = ۰). گزارش مکانیکی با
> `npm run check:data` در `front/.preview/static-data-report.md` نوشته می‌شود.
> قاعدهٔ حاکم ADR-022 است: هر دادهٔ اطلاعاتی از API؛ `constants.js` فقط متادیتا.
> همهٔ موج‌ها (B9 سایت، B10 پنل مدیریت، B11 آگهی/کارجو، B12 محصول/نمایشگاه،
> B13 پروفایل شرکت/دام، B14 چت/چک‌لیست/رزومه/خدمات) وصل شده‌اند.

## ۱) `core/api/http.js`

- دو کلاینت: `api` (با توکن) و `publicApi` (ورود/تمدید).
- `baseURL = env.apiUrl` (پیش‌فرض `/api`؛ در توسعه پروکسی Vite).
- هدر `Authorization` از `tokenStorage`؛ هدر `X-Request-Id` برای ردیابی.
- هدر `Accept-Language` از `i18n.language` روی **هر** درخواست می‌رود
  (پیام‌های سیستمی API دوزبانه)؛ با سوییچ زبان بدون ریلود هم به‌روز می‌شود.
- پاسخ موفق: پوشش `ApiResponse` باز می‌شود و **`data` خالص** برمی‌گردد.
- پاسخ خطا: `AppError` پرتاب می‌شود.
- لاگ HTTP فقط در توسعه و با `VITE_ENABLE_HTTP_LOG=true` (بدون بدنه).

## ۲) تمدید توکن (Single Flight)

```
درخواست → 401
  ├─ اگر auth endpoint یا retry قبلی → خطا
  └─ refreshPromise مشترک:
        POST /auth/refresh
        ├─ موفق: ذخیرهٔ توکن‌های جدید + رویداد auth:refreshed + تکرار درخواست
        └─ ناموفق: پاک‌سازی + رویداد auth:expired + AppError(AUTH_EXPIRED)
```

- ده درخواست هم‌زمان = یک refresh.
- `auth:refreshed` در `AppProviders` کاربر را به‌روز می‌کند.
- `auth:expired` نشست را پاک و به `/login` می‌برد.
- مسیرهای `/auth/login` و `/auth/refresh` هرگز تمدید را تحریک نمی‌کنند.

## ۳) سرویس فیچر

```js
export const filesApi = {
  upload: (file, visibility = 'public') => {
    const body = new FormData();
    body.append('file', file);
    body.append('visibility', visibility);
    return api.post('/files', body);
  },
  remove: (id) => api.delete(`/files/${id}`),
};

export const dictionaryApi = {
  provinces: () => api.get('/provinces'),
  cities: (provinceId) => api.get('/cities', { params: { provinceId } }),
  categories: (kind) => api.get('/categories', { params: { kind } }),
};
```

قواعد:

- مسیر با `/` شروع می‌شود (نسبت به baseURL).
- پارامتر خالی (`''`/`undefined`) فرستاده نمی‌شود.
- payload دقیقاً شکل DTO بک‌اند؛ تبدیل/نگاشت در صفحه یا schema.
- سرویس `try/catch` ندارد؛ خطا از http می‌آید.

## ۴) Query و Mutation

```js
export const useCompanies = (params) =>
  useQuery({
    queryKey: QUERY_KEYS.companies.list(params),
    queryFn: () => companiesApi.list(params),
    placeholderData: keepPreviousData,
  });
```

- Query Key از `QUERY_KEYS` ساخته می‌شود (نه رشتهٔ دستی).
- `staleTime` پیش‌فرض ۳۰ ثانیه؛ برای دادهٔ حساس/سریع، در همان hook تنظیم کن.
- Mutation پس از موفقیت: `invalidateQueries` + `toast.success`.
- `onError` عمومی در صفحه با `notifyError` (نه در هر hook، تا پیام دوباره
  تکرار نشود).
- حدس کشور موبایل از `useDefaultCountry` (`shared/hooks`) می‌آید؛ یک Query
  سراسری `QUERY_KEYS.site.geoCountry` روی `GET /geo-country` با کش طولانی —
  نتیجه `resolveDefaultCountry` (ذخیرهٔ کاربر → IP → مرورگر → ایران) است.

## ۵) صفحه‌بندی و فیلتر

- صفحه/جست‌وجو/وضعیت در **URL** (`useSearchParams`) نگه داشته می‌شوند:
  لینک قابل اشتراک، بازگشت مرورگر درست.
- جست‌وجو با `useDebouncedValue` (۴۰۰ms).
- تغییر فیلتر → `page=1`.
- `isFetching` برای نشانگر «به‌روزرسانی» جدا از `isLoading` اولیه.

## ۶) کش و خروج

- `queryClient` در `core/query/queryClient.js`.
- در خروج، دادهٔ کاربر از حافظه پاک می‌شود (unmount)؛ برای دادهٔ بسیار حساس
  `queryClient.clear()` را در `handleLogout` صدا بزن.
- هرگز دادهٔ یک کاربر را با کلید مشترک بین کاربران کش نکن.

## ۷) خطاهای شبکه/تایم‌اوت

- `NETWORK`/`TIMEOUT` با پیام فارسی و امکان تلاش دوباره.
- `retry` پیش‌فرض فقط برای شبکه و ۵xx (حداکثر ۲ بار).
- ۴xx تکراری تلاش نمی‌شود.

## ۸) کلیدهای کش (`core/api/queryKeys.js`)

- برای هر دامنه یک ریشه (`all`) + کلیدهای `list/detail/mine/...`.
- `list(params)` پارامترها را نرمال و **مرتب** می‌کند تا ترتیب کلید، کش را نشکند.
- کلید دستی در صفحه ننویس؛ اگر کلیدی نیست، اول به `QUERY_KEYS` اضافه کن.

## ۹) حالت‌های نمایش (`QueryState` / `QueryBoundary`)

```jsx
<QueryBoundary query={jobsQuery} skeleton={<Skeleton />} emptyTitle="…">
  {(data) => data.items.map((item) => <Card key={item.id} item={item} />)}
</QueryBoundary>
```

- ترتیب: بارگذاری → خطا (با دکمهٔ تلاش دوباره) → خالی → محتوا.
- «خالی» باید **صریح** تعریف شود (`isEmpty`)، نه حدس از طول آرایه.
- `QueryState` برای بلوک‌های داخل فرم/کنار جداول؛ `QueryBoundary` برای کل بخش.
- اسکلت بارگذاری هم‌ابعاد محتوای نهایی باشد تا پرش چیدمان نباشد.

## ۱۰) آپلود فایل (`features/*/services` + `core/api/filesApi.js`)

- `filesApi.upload(file, { onProgress, signal, visibility })` — `FormData` با فیلد
  `visibility` (`public`/`private`).
- ⚠️ روی کلاینت `http.js` هیچ `Content-Type` پیش‌فرضی نگذارید. با پیش‌فرض
  `application/json`، axios بدنهٔ `FormData` را به JSON تبدیل می‌کند و فایل هرگز
  ارسال نمی‌شود (سرور: «فایلی برای آپلود ارسال نشده است»). axios برای بدنهٔ شیء
  خودش JSON و برای `FormData` خودش `multipart` با boundary را می‌گذارد.
- آدرس نمایش: `/api/files/{id}`؛ دانلود باینری: `filesApi.download(id)` → `Blob`.
- فایل خصوصی فقط با توکن معتبر؛ در UI از `useAuthStore` وضعیت را کنترل کن.

## ۱۱) الگوی مرجع: فیچر Jobs

ترتیب لایه‌ها (همین ترتیب را در فیچرهای دیگر تکرار کن):

```
features/jobs/
  services/jobsApi.js      ← فقط تماس HTTP، خروجی data خالص
  hooks/useJobs.js         ← useQuery/useMutation + QUERY_KEYS + toast + invalidate
  constants.js             ← برچسب‌ها/آیکون‌ها/فرمت‌بندی (بدون دادهٔ نمونه)
  components/JobCard.jsx   ← کارت خالص، فقط props
  pages/JobsListPage.jsx    ← فیلتر/صفحه در state، داده از hook
```

- صفحه هیچ‌گاه `axios`/`api` را مستقیم import نمی‌کند.
- کارت‌ها داده نمی‌آورند؛ فقط نمایش می‌دهند (قابل تست و استفادهٔ دوباره).
- فیلدهای نمایشی خالی حذف می‌شوند (نه چاپ «—») تا ظاهر پروتوتایپ حفظ شود.

## ۱۱.۱) الگوی مرجع دوم: محتوای خبرینو (`features/news`)

```
features/news/
  services/newsApi.js             ← /articles, /videos, /courses, /banners (publicApi)
  hooks/useNews.js                ← useArticles/useVideos/useCourses + QUERY_KEYS.content.*
  components/NewsArticlesRail.jsx ← داده از useArticles؛ skeleton/خطا/خالی دارد
  constants.js                    ← تصویر جایگزین + چیپ دسته‌ها (بدون آرایهٔ نمونه)
```

- تصویر کارت: `article.coverUrl` و در نبودش `NEWS_FALLBACK_COVER` (نه رشتهٔ خام در JSX).
- زمان مطالعه از طول `body` محاسبه و با `toPersianDigits` فارسی می‌شود.
- سه حالت اجباری: `isPending` → skeleton، `isError` → پیام خطا، خالی → «هنوز خبری منتشر نشده است».
- **مرز فیچر:** ریل «ویژه‌ها» دادهٔ `/api/providers/featured` را لازم دارد ولی
  `news` اجازهٔ import از `features/services` را ندارد؛ پس تماس HTTP در
  `newsApi.featuredProviders` تعریف شده و فقط کلید کش مشترک
  (`QUERY_KEYS.providers.featured`) استفاده می‌شود. اگر این تکرار در فیچر سوم هم
  پیش آمد، سرویس مشترک را به `shared/` منتقل کن، نه به فیچر.
- ریل دست‌چین است (ADR-025): `{ items, isCurated }`؛ تا وقتی چیزی ویژه نشده،
  سرور همان ترتیب امتیاز را می‌دهد و فرانت تفاوتی در نمایش ندارد.
### ۱۱.۲) قاعدهٔ شکل پاسخ فهرست‌ها

هر Endpoint فهرست **باید** `PagedResult<T>` بدهد (`items`, `totalCount`, `page`, `pageSize`)،
نه آرایهٔ خام. علت: بدون `totalCount` صفحه‌بندی UI و «مشاهده همه» قابل پیاده‌سازی نیست.

- نمونهٔ اصلاح‌شده: `GET /api/courses` که قبلاً `CourseDto[]` برمی‌گرداند و اکنون
  `PagedResult<CourseDto>` است (`ListCoursesUseCase` + `CountCoursesAsync` در مخزن).
- در فرانت، hook همیشه با `data?.items` و `data?.totalCount` کار می‌کند
  (`useCourses`, `useVideos`, `useArticles`).
- اگر Endpointی آرایهٔ خام برگرداند، آن را **باگ قرارداد** بدان: یا بک‌اند را اصلاح کن
  یا در `backend/docs/API-CONTRACT.md` انحراف را مستند کن؛ normالایز کردن در فرانت
  کافی نیست.
### ۱۱.۳) الگوی سوم: دادهٔ مشترک بین چند فیچر (`shared/ratings`)

سه پنل `vet`، `consultant` و `sv` عیناً «امتیازات و نظرات» را نشان می‌دهند ولی
فیچرها اجازهٔ import از یکدیگر ندارند. راه‌حل: ماژول مشترک.

```
shared/ratings/
  ratingsApi.js          ← myProvider (/providers/me), summary, reviews
  useRatings.js          ← useMyProviderProfile, useRatingSummary, useTargetReviews
  RatingSummaryCard.jsx  ← نمایشی، داده از props
  ReviewList.jsx         ← نمایشی + سه حالت بارگذاری/خطا/خالی
```

### ۱۱.۵) `jobseeker` — الگوی رابط کاربری «فقط-خودم»

```
features/jobseeker/
  services/jobseekerApi.js   ← savedJobs/saveJob/unsaveJob, myApplications, myResume
  hooks/useJobseeker.js      ← useSavedJobs, useMyApplications, useUnsaveJob (mutation + invalidate)
```

- مسیرهای `saved-jobs`، `applications/mine` و `resumes/mine` فقط `[Authorize]`
  دارند (بدون مجوز اختصاصی)؛ ولی all صفحه‌ها باید گیت `isAuthenticated`
  داشته باشند تا برای مهمان درخواست ۴۰۱ صادر نشود.
- حذف از ذخیره‌ها یک **mutation** است و با
  `invalidateQueries(QUERY_KEYS.jobs.saved)` فهرست را تازه می‌کند.
- `ApplicationDto` فیلد `jobTitle` ندارد؛ عنوان نمایشی از `coverLetter` یا
  متن ثابت ساخته می‌شود و وضعیت با نگاشت `pending/reviewed/shortlisted/rejected/hired`
  برچسب می‌گیرد. فیلد ناموجود را در UI حدس نزن.
### ۱۱.۴) دادهٔ پنل ارائه‌دهنده (`shared/provider-panel`)

```
shared/provider-panel/
  providerPanelApi.js      ← myProvider, myOfferings, providerAppointments, myAppointments
  useProviderPanel.js      ← useProviderAppointments, useMyOfferings
  appointmentStatus.js     ← نگاشت وضعیت نوبت به برچسب/رنگ (بدون رشتهٔ کلاس پویا)
  ProviderDashboard.jsx    ← داشبورد کامل ارائه‌دهنده، پارامترها: title/profilePath/ratingsPath/appointmentsPath
```

- سه داشبورد vet/consultant/sv فقط یک wrapper نازک روی ProviderDashboard هستند؛
  تفاوتشان عنوان و مسیرهاست. فیچر تازه‌ای که همین شاخص‌ها را می‌خواهد،
  نباید کامپوننت را کپی کند.
- `GET /api/appointments/provider` نوبت‌های **سمت ارائه‌دهنده** است؛
  `/api/appointments/mine` برای درخواست‌کننده.
- «درخواست جدید» در داشبوردهای پروتوتایپ، Endpoint اختصاصی ندارد؛ به‌جای عدد
  ساختگی، شاخص واقعی **«در انتظار تأیید»** از `status === 'pending'` نمایش داده
  می‌شود. هرگز عدد نمونه در UI نگذار.
قاعدهٔ تصمیم: اگر منطق برای **دو یا چند** فیچر یکسان است و به دامنهٔ یک فیچر
خاص تعلق ندارد → `shared/<موضوع>/`. اگر فقط یک فیچر مصرف‌کننده دارد → همان فیچر.

- صفحه‌ها فقط ترکیب‌اند و با `useAuth().isAuthenticated` کوئری را فعال می‌کنند؛
  برای کاربر مهمان **هیچ درخواست ۴۰۱** صادر نمی‌شود (audit روی خطای کنسول حساس است).
- `targetType` در بک‌اند یکی از `provider`/`product`/`company` است
  (`ReviewTargets.All`)؛ مقدار نامعتبر ۴۰۰ می‌دهد.
## ۱۲) گاردِ دادهٔ درون‌خطی

```powershell
cd front; npm run check:no-inline-data
```

- چهار قاعده (نسخهٔ ۲): `record-array` (آرایهٔ رکوردهای دامنه)،
  `chart-series` (`*_BARS`/`*_SERIES`/`*_POINTS`)، `counted-number`
  (عدد + واحد شمارش فارسی مثل «۲۸ دامداری») و `sample-record-text`
  (رکورد نمونه مثل «دکتر … »).
- بدهی موجود در `scripts/static-data-baseline.json` (سقف هر فایل) ثبت شده است؛
  **فقط کاهش** مجاز است و رشد گارد را قرمز می‌کند. پس از پرداخت بدهی هر فایل،
  سطرش را با `node scripts/check-no-inline-data.mjs --report --write-baseline`
  بازتولید کن.
- گارد در `npm run check` اجرا می‌شود؛ `npm run check:data` گزارش کامل می‌سازد.

### ۱۱.۶) الگوی موج B9: دادهٔ «سایت» (خانه، جست‌وجو، CMS، اعلان)

```
features/site/
  services/siteApi.js          ← home, search, page(slug), faqs, stats, contact,
                                 notifications (+ markRead/markAllRead)
  hooks/useSiteContent.js      ← useHome, useGlobalSearch, useCmsPage, useFaqs,
                                 useSiteStats, useContactMutation, useNotifications
  schemas/contactSchema.js     ← zod فرم تماس (آینهٔ ContactRequest)
  components/CmsDocumentPage.jsx ← قالب مشترک صفحه‌های حقوقی CMS
```

- **اعلان‌ها از Chat می‌آیند** (`/api/notifications`) ولی صفحه‌اش در `site` است؛
  فیچرها فیچر دیگر را import نمی‌کنند، پس سرویس در `site` است و **کلید کش**
  (`QUERY_KEYS.chat.notifications`) مشترک می‌ماند تا شمارندهٔ زنگ هم تازه شود.
- شمارندهٔ تب‌های جست‌وجو و اعلان‌ها از همان پاسخ سرور ساخته می‌شود؛ هیچ عددی
  در صفحه نوشته نمی‌شود (ADR-019).
- صفحه‌های حقوقی (`/terms`، `/privacy`) با `CmsDocumentPage` از `pages/{slug}`
  می‌خوانند؛ تاریخ «آخرین بروزرسانی» از `updatedAt` همان رکورد است.
- «آمار ما» در `/about` از `/api/stats` می‌آید (کاربر/شرکت/دامداری/مقاله)؛
  هیچ عدد ثابتی در صفحه نمانده است.
- «راه‌های ارتباطی» در `/contact` (تلفن/ایمیل/نشانی/ساعت کاری) اطلاعات ثابت
  سازمان است و در UI می‌ماند؛ فرم اما واقعاً `POST /api/contact` می‌زند.

### ۱۱.۷) الگوی موج B10: پنل مدیریت (۱۸ صفحه)

```
features/admin/
  services/adminApi.js          ← dashboard/users/queues/pending/finance/reports/
                                  audit/security/settings + فهرست‌های دامنه‌ای
  hooks/useAdmin.js             ← useAdminDashboard/Users/Queues/Pending/Finance/
                                  Reports/AuditLogs/Security/Settings + useSetUserStatus
                                  + useAssignRoles + useCompanies/Jobs/Ads/Providers/
                                  Livestock/Complaints/Tickets/Invoices/Articles/Plans/Pages
  components/AdminTable.jsx     ← جدول مشترک (ستون‌ها با render، حالت خالی، «x از y»)
  components/AdminFilterChips.jsx ← چیپ فیلتر تک‌انتخابی
  components/AdminListScaffold.jsx ← مسیر + سرصفحه + آمار + فیلتر + جدول + صفحه‌بندی
  components/AdminMiniStats.jsx / AdminStatCard.jsx ← کارت شاخص (پرپس‌محور)
```

قواعدی که این موج تثبیت کرد:

- **فهرست‌های دامنه‌ای در سرویس پنل**: صفحه‌های `admin/*` جدول شرکت/شغل/آگهی/دام…
  را نشان می‌دهند ولی فیچرها فیچر دیگر را import نمی‌کنند؛ پس متدهای فقط-خواندنی
  همان مسیرها در `adminApi` تعریف شده‌اند، نه در فیچر مبدأ.
- **مدیر همهٔ وضعیت‌ها را می‌بیند** چون سرور بر اساس مجوز تصمیم می‌گیرد:
  `/api/jobs?status=` و `/api/ads?status=` برای دارندهٔ `*.moderate` فیلتر را
  اعمال می‌کنند. هیچ فیلتری در کلاینت «شبیه‌سازی» نمی‌شود.
- **چیپ بی‌اثر نمی‌گذاریم**: `/api/articles` پارامتر status ندارد؛ صفحهٔ محتوا
  چیپ وضعیت ندارد و فقط ستون وضعیت را نشان می‌دهد (چیپ بی‌اثر بدتر از نبودنش است).
- **نمودار بدون دادهٔ ساختگی**: درآمد ماهانه Endpoint تجمیعی ندارد؛ داشبورد
  سری روزانهٔ سفارش‌ها را از `/api/admin/reports/summary` رسم می‌کند و
  نمودارهای صفحهٔ گزارش هم از همان چهار سری ساخته می‌شوند (ADR-019).
- **تغییر وضعیت/نقش کاربر** mutation است و `QUERY_KEYS.admin.all` را invalidate
  می‌کند تا هم فهرست و هم شمارنده‌های داشبورد تازه شوند.
- نقش‌ها با برچسب فارسی از `core/access/roles.js` نمایش داده می‌شوند (آینهٔ
  `Roles.Label` در بک‌اند)؛ نقش ناشناخته خالی نمایش داده نمی‌شود.

### ۱۱.۸) الگوی موج B11: آگهی‌ها و کارجویان

```
features/ads/
  constants.js                  ← فقط متادیتا: AD_CATEGORY_META / AD_STATUS_META /
                                  AD_TABS + متادیتای فرم ثبت (AD_TYPES/placeholder)
  services/adsApi.js            ← list/detail/summary/categories/mine/create/update
                                  + provinces/cities (دیکشنری فرم ثبت)
  hooks/useAds.js               ← useAds(params) / useAd(id) / useAdsSummary /
                                  useMyAds / useCreateAd / useAdCategories /
                                  useAdProvinces / useAdCities
features/jobs/
  constants.js                  ← فقط برچسب نوع استخدام/آیکون/قالب حقوق و زمان
  hooks/useJobs.js              ← + useJobseekers(params, enabled) / useJobseeker(id)
```

قواعدی که این موج تثبیت کرد:

- **شمارندهٔ تب از سرور**: تب‌های آگهی فقط `key`/برچسب دارند؛ عدد کنار هر تب از
  `/api/ads/summary` (`total`، `byCategory`، `approved`، `totalViews`) می‌آید.
  هیچ عددی در `constants.js` نوشته نمی‌شود.
- **شناسهٔ نامعتبر، درخواست نمی‌فرستد**: مسیرهای قدیمی پروتوتایپ مثل `/ads/1`
  با شناسهٔ GUID سنجیده می‌شوند و `useAd(null)` خاموش می‌ماند؛ صفحه حالت
  «پیدا نشد» نشان می‌دهد، نه ۴۰۴ در کنسول (گارد audit).
- **کارجویان فقط با مجوز**: `/jobs` فهرست رزومه‌ها را با `jobseekers.read` می‌خواند؛
  بدون مجوز پیام «دسترسی محدود» می‌آید و `enabled` کوئری خاموش است (بدون ۴۰۳).
- **ثبت و ویرایش آگهی واقعی است**: `/ads/new` با `POST /api/ads` و
  `/ads/:id/edit` با `PUT /api/ads/{id}` ذخیره می‌شود؛ هر دو از کامپوننت مشترک
  `AdForm` استفاده می‌کنند تا اعتبارسنجی (عنوان ۳–۲۰۰، توضیحات ۱۰–۵۰۰۰، قیمت
  نامنفی) یکی بماند. دسته/استان/شهر از `/categories?kind=ad` و
  `/provinces`/`/cities` می‌آید. بعد از ثبت/ویرایش، کاربر به `/ads/my` می‌رود و
  وضعیت‌ها همان `AdStatuses` بک‌اند است (`pending → approved`)، نه `published`.
- **ویرایش فقط تا قبل از تأیید**: دامنه اجازهٔ تغییر آگهی `approved` را نمی‌دهد؛
  فرم در آن حالت غیرفعال است و در «آگهی‌های من» هم لینک ویرایش نمایش داده
  نمی‌شود. سرور مالکیت (`OwnerId`) را مستقل بررسی می‌کند. صفحهٔ ویرایش آگهی را
  با توکن می‌خواند (`useMyAd`) چون نسخهٔ عمومی `GET /ads/{id}` برای مهمان فقط
  آگهی زنده را برمی‌گرداند و آگهی در انتظار/ردشده ۴۰۴ می‌شود.
- **متادیتای دسته در کلاینت، داده در سرور**: `categoryKey` از DTO می‌آید و فقط
  برچسب/آیکون/رنگ آن در `AD_CATEGORY_META` نگاشت می‌شود؛ کلید ناشناخته هم
  برچسب پیش‌فرض می‌گیرد (خالی نمی‌ماند).
- **جست‌وجوی کاربر اعتبارسنجی دارد**: فرم جست‌وجو با zod (`schemas/`) طول عبارت را
  می‌سنجد؛ ورودی نامعتبر toast می‌دهد و کوئری نمی‌فرستد.

### ۱۱.۹) نگهبان رندر پنل مدیریت

صفحه‌های `/admin/*` داده را با TanStack Query می‌خوانند. اگر مهمان وارد شود و
پوسته فرزند را رندر کند، چند درخواست ۴۰۱ به شبکه می‌رود و audit قرمز می‌شود.
`app/layout/AdminGuard.jsx` رندر `<Outlet />` را مشروط می‌کند:

- بدون توکن → کارت «برای دیدن پنل مدیریت وارد شوید» + لینک `/login`؛
- بدون `reports.read` → کارت «دسترسی مدیریتی ندارید»؛
- در غیر این صورت فرزند رندر می‌شود.

همین الگو برای هر پوستهٔ دیگری که فرزندهایش کوئری محافظت‌شده دارند لازم است.

### ۱۱.۱۰) الگوی موج B12: محصول و نمایشگاه

```
features/catalog/
  constants.js                  ← فقط متادیتا: FARM_FOCUS_FILTERS /
                                  COMPANY_INDUSTRY_FILTERS / EXPO_CATEGORY_CHIPS /
                                  EXPO_FLAG_CHIPS / PRODUCT_FLAG_BADGES / PRODUCT_TABS
  services/catalogApi.js        ← products / product / productCategories /
                                  reviews / reviewSummary / expos / expo /
                                  companyJobs / productDocAccess /
                                  requestProductDocAccess
  hooks/useCatalog.js           ← useProducts / useProduct / useProductCategories /
                                  useReviews / useReviewSummary / useExpos / useExpo /
                                  useCompanyJobs / useProductDocAccess /
                                  useRequestProductDocAccess
```

قواعدی که این موج تثبیت کرد:

- **صفحهٔ محصول از DTO ساخته می‌شود، نه از کپی پروتوتایپ**: گالری، خلاصه، مشخصات و
  کارت شرکت همه prop می‌گیرند؛ مقدارها از `ProductDto` و `CompanyDto` می‌آیند.
  تب‌هایی که API ندارند (مستندات/پروژه‌ها/نمای ۳۶۰) حذف شدند — چیپ و تبِ بی‌داده
  بهتر از تبِ ساختگی است.
- **امتیاز و توزیع از سرور**: `/api/reviews/summary` میانگین و توزیع ۵..۱ را
  می‌دهد؛ نوارها از همان اعداد ساخته می‌شوند و «۴۸ ارزیابی» دستی حذف شد.
- **پوسته‌شدن پاسخ تفصیلی در هوک، نه در کامپوننت**: `GET /api/products/{idOrSlug}`
  پاسخ `{ product, docs }` می‌دهد؛ `useProduct` فقط `product` را برمی‌گرداند تا
  `ProductDto` به مصرف‌کننده برسد (باگ «قیمت/واحد —» روی صفحهٔ محصول که با
  دادهٔ واقعی پیدا شد). بقیهٔ هوک‌های تفصیلی (`useCompany`، `useExpo`) DTO خالص
  می‌گیرند؛ اگر قراردادشان پیچید، همان‌جا باز شود.
- **همهٔ شمارنده‌ها از پاسخ سرور**: عنوان «محصولات (n)» از `totalCount` و برچسب
  صفحه‌بندی از `totalPages` می‌آید.
- **اسلاگ نامعتبر → بدون درخواست**: `/product/1` (مسیر پروتوتایپ) اسلاگ معتبر نیست؛
  کوئری خاموش می‌ماند و صفحه «محصول پیدا نشد» نشان می‌دهد (همان الگوی آگهی).
- **چیپ دسته از API**: چیپ‌های نمایشگاه از `/api/categories?kind=product` ساخته
  می‌شوند؛ نام فارسی از دیتابیس می‌آید و در `constants.js` تکرار نمی‌شود.

### ۱۱.۱۱) الگوی موج B13: پروفایل شرکت و دام

```
features/company/             ← پنل شرکت (محصول/استعلام/چک‌لیست/نظرات/همکاران)
  services/companyApi.js      ← myCompany / products / addProduct / quotes /
                                answerQuote / rejectQuote / checklists / comments /
                                staff / addStaff / docAccessRequests /
                                decideDocAccess
  hooks/useCompanyPanel.js    ← همهٔ هوک‌ها با پارامتر `enabled`
features/farm/                ← پنل دامدار (فارم/همکار/گزارش/ویزیت/دستگاه)
  services/farmApi.js         ← farms / staff / reports / vetRequests /
                                devices / requestDeviceService
  hooks/useFarmPanel.js       ← useMyFarms(enabled) / useMyAppointments(enabled) /
                                useMyDevices(enabled) / useDeviceServiceRequest
features/seller/              ← پنل فروشنده (سفارش/پیام/پروفایل)
features/profile/             ← پروفایل کاربر (سفارش/علاقه‌مندی/پیام/وضعیت/تنظیمات)
```

قواعدی که این موج تثبیت کرد:

- **گیت `enabled` برای همهٔ کوئری‌های محافظت‌شده**: صفحات پنلی با
  `const { isAuthenticated } = useAuth()` و `useX(isAuthenticated)` صدا زده می‌شوند.
  مهمان نباید درخواست ۴۰۱ بفرستد؛ هم `npm run audit` تمیز می‌ماند و هم اسکلت
  سایدبار پنل بدون ریدایرکت دیده می‌شود.
- **شناسهٔ نامعتبر → بدون درخواست**: `/company/1` (از پروتوتایپ) نه GUID است نه
  اسلاگ متنی؛ `isCompanyRef()` کوئری را خاموش و صفحه «شرکت پیدا نشد» را نشان
  می‌دهد (همان الگوی محصول/آگهی).
- **فرم‌ها همه با zod**: هر فیچر فرم‌دار `schemas/` دارد
  (`farmSchemas.js`، `productSchema.js`، `chatSchema.js`، `checklistSchema.js`،
  `resumeSchema.js`، `profileSchema.js`، `shopProfileSchema.js`)؛ پیام خطا از
  `firstIssue(result)` می‌آید و اعتبارسنجی سمت سرور جای آن را نمی‌گیرد.

### ۱۱.۱۲) الگوی موج B14: چت، چک‌لیست، رزومه، خدمات

- **`features/chat`** — `services/chatApi.js` + `hooks/useChat.js`
  (`useConversations(enabled)`، `useMessages(id, enabled)`، `useSendMessage`).
  فهرست گفتگوها از سرور نام طرف مقابل، متن آخرین پیام، تعداد پیام و تعداد
  خوانده‌نشده را می‌گیرد (`ConversationDto` گسترش‌یافت — بند §۱۲ در
  `backend/docs/API-CONTRACT.md`).
- **`features/checklist`** — قالب‌ها از `/api/checklists`، اجرا با
  `POST /api/checklists/{id}/runs` و ثبت پاسخ‌ها با
  `PATCH /api/checklists/runs/{runId}`؛ نتیجه از `GET /api/checklists/runs/mine`.
  مسیرها پارامتر کوئری می‌گیرند (`/checklist/run?id=…`، `/checklist/result?run=…`)
  چون صفحهٔ مسیر ثابت است.
- **`features/jobseeker`** — رزومه از `/api/resumes/mine` (PUT همان مسیر)؛
  درخواست‌ها از `/api/applications/mine`؛ درصد تکمیل با `resumeProgressOf` از
  خود رزومه محاسبه می‌شود (نه عدد ثابت).
- **`features/services`** — پروفایل عمومی از `/api/providers/{id}` + امتیاز
  (`/api/reviews/summary`)؛ پنل دامپزشک/مشاور از `shared/provider-panel`
  (`/providers/me`، `/providers/me/offerings`، `/appointments/provider`).
  شش صفحهٔ پنل ارائه‌دهنده فقط wrapper نازک روی سه کامپوننت مشترک‌اند.
- **`news`** — ریل‌های خبری از `/api/articles`، `/api/videos`، `/api/courses`،
  `/api/stories`؛ نگاشت نوع رسانه در `constants.js` (متادیتا) و کارت‌ها از DTO.

### ۱۱.۱۳) موج A7: هم‌ترازی با `Knowledge/html2`

- **فیلتر صنعت شرکت** — `GET /api/companies?industry=khorak|tajhiz|daru`؛ برچسب
  فارسی فقط در `COMPANY_INDUSTRY_FILTERS` (متادیتا) است، مقدار از API.
- **پرچم/ویژهٔ محصول** — `GET /api/products?flag=new|discount|warranty|express`
  و `?featured=true`؛ فیلدهای `isNew`/`discountPercent`/`hasWarranty`/
  `isExpressDelivery`/`isFeatured` از DTO می‌آیند و بج کارت با
  `productHasFlag` (فقط منطق نمایشی) ساخته می‌شود.
- **نمایشگاه تک‌درخواستی** — صفحهٔ `/expo` یک‌بار با `pageSize=36` می‌خواند و
  گروه دسته (`EXPO_CATEGORY_CHIPS` با چند `categoryKey`) + پرچم را سمت کلاینت
  اعمال می‌کند؛ تب/فیلتر در `?cat=`/`?flag=` می‌ماند و صفحه‌بندی حذف شده است.
- **تب‌های آگهی** — `AD_TABS` با `match` خالص روی `categoryKey` (پسوند
  `*-buy`/`*-sale`/`job`)؛ صفحه یک dataset کامل می‌گیرد و شمارندهٔ تب‌ها هم از
  همان فهرست است (`?tab=` در URL).
- **کارجویان** — `GET /api/jobseekers?category=&openToWork=` و شمارندهٔ چیپ‌ها از
  `GET /api/jobseekers/summary` (`total`/`openToWork`/`byCategory`)؛ هر دو پشت
  `jobseekers.read` و با `enabled=canRead` صدا زده می‌شوند.
- **نمای مدیریتی کارجویان** (پنل `/admin/jobseekers`) — `GET /api/jobseekers/admin`
  (همهٔ رزومه‌ها: `search`/`category`/`isPublic` + هویت حساب مالک)،
  `GET /api/jobseekers/admin/{id}` و `PUT /api/jobseekers/admin/{id}` (بدنه همان
  `ResumeRequest` خود کارجو). هر سه پشت `jobseekers.manage` هستند — عمداً جدا از
  `jobseekers.read` که نقش کارجو هم دارد (وگرنه هر کارجو رزومهٔ بقیه را می‌خواند).
- **تب «استخدام» شرکت** — `catalogApi.companyJobs(companyId)` مسیر عمومی
  `/jobs?companyId=` را صدا می‌زند تا فیچر `catalog` به فیچر `jobs` وابسته نشود
  (مرز فیچرها). لینک «همهٔ آگهی‌ها» به `/jobs/list?companyId=…` می‌رود.
- **آگهی‌های بدون بک‌اند تازه** — تب‌های چهارگانه با همان `GET /api/ads` کار
  می‌کنند؛ نیازی به Endpoint یا مجوز تازه نبود.

## ۱۳) نکتهٔ ساخت (PostCSS)

پروژه فایل `postcss.config` ندارد و Tailwind v4 با پلاگین Vite کار می‌کند؛
`css.postcss = {}` در `vite.config.js` جست‌وجوی خودکار PostCSS را می‌بندد و از
خطای `Unexpected end of JSON input` در build جلوگیری می‌کند.