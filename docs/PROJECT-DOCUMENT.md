# مستند وضعیت پروژه — سامانهٔ مدیریت کلینیک

> **نسخه:** ۲٫۰ — **تاریخ:** ۱۳ دسامبر ۲۰۲۶ (۲۲ آذر ۱۴۰۵)
> **دامنه:** کل مخزن `clinik` (بک‌اند، فرانت، داده، امنیت، استقرار، مستندات)
> **وضعیت سند:** جاری — جایگزین نسخهٔ قبلی که دامنهٔ «دام و طیور» را توصیف می‌کرد

---

## ۰) روش تهیه و اعتبارسنجی

این سند بر پایهٔ **کد اجراشده** نوشته شده، نه شرح محصول هدف. برنامهٔ کامل
محصول و نقشهٔ راه در [`clinic-app-plan.md`](./clinic-app-plan.md) است؛ این سند
فقط «تا امروز چه ساخته و تأیید شده» را ثبت می‌کند (طبق قاعدهٔ «کد منبع حقیقت
است»).

شواهد اجرایی این نسخه:

| بررسی | نتیجه |
| --- | --- |
| `dotnet build Clinic.sln` | موفق |
| `dotnet test Clinic.sln` | سبز (تست‌های دامنهٔ `Care` + ماتریس نقش) |
| `npm run check` (فرانت) | سبز — lint، مرز، مجوز، no-inline-data، ساختار، i18n، آیکون، لینک |
| `npm run build` (فرانت) | موفق + بودجهٔ باندل رعایت شد |
| `node scripts/check-docs.mjs` | سبز |

> ⚠️ **نکتهٔ صداقت:** ادعاهای کارایی/پاریتی/تعداد صفحهٔ نسخهٔ قبلیِ iFarm حذف
> شده‌اند؛ این اسکلت هنوز آن سنجه‌ها را ندارد و نباید ادعا شوند.

## ۱) خلاصهٔ مدیریتی

هدف: وب‌اپ جامع مدیریت کلینیک چندتخصصی با بخش داخلی کارکنان و بخش عمومی
بیمار. مخزن از یک **قالب زیرساختی تیمی** (نمونهٔ دام و طیور) مشتق شده و تا
امروز:

- زیرساخت چهارچوب کامل و آزموده است (لایه‌ها، JWT/OTP، مجوز کلیدمحور، قرارداد
  پاسخ، محدودیت نرخ، حسابرسی، حذف نرم، RTL، i18n، استقرار).
- **یک برش عمودی دامنه** ساخته شده: `Care` (بیمار، پزشک، خدمت، برنامهٔ حضور،
  نوبت) با API و پنل فرانت.
- بقیهٔ دامنهٔ کلینیک (رزرو آنلاین، پرداخت، پروندهٔ بالینی، صف، گزارش، نقش‌های
  کلینیکی) **ساخته نشده** و در فازهای `clinic-app-plan.md` §۱۴ تعریف شده است.

## ۲) پشتهٔ فناوری

| لایه | فناوری |
| --- | --- |
| بک‌اند | ASP.NET Core `net8.0`، EF Core 8 + SQL Server، FluentValidation، JWT، BCrypt، Serilog، Swashbuckle |
| فرانت | React 19، Vite، Tailwind 4، React Router 7، TanStack Query 5، axios، react-hook-form + zod، i18next |
| آزمون | xUnit (بک‌اند)؛ گاردهای ایستای فرانت + smoke/e2e |
| استقرار | Docker Compose (SQL + API + Nginx) و مسیر IIS |

## ۳) معماری

### ۳٫۱) بک‌اند — Clean Architecture چهارلایه

```
backend/
├── 1.Core/Clinic.Core/          ← دامنه، قرارداد مخزن/سرویس، مجوز (بدون EF/ASP.NET)
├── 2.Application/Clinic.Application/  ← UseCase، DTO، Validator
├── 3.Infrastructure/Clinic.Infrastructure/  ← EF Core، JWT، bcrypt، حسابرسی، فایل
├── 4.EndPoints/Clinic.API/      ← کنترلر، Middleware، Policy، Rate Limit، Swagger
└── Tests/Clinic.Tests/          ← xUnit
```

قاعدهٔ وابستگی: `4.EndPoints → 2.Application → 1.Core` و
`3.Infrastructure → 1.Core`. `SaveChanges` فقط در `IUnitOfWork` از UseCase.
جزئیات: [`ARCHITECTURE.md`](./ARCHITECTURE.md) و [`backend/docs/`](../backend/docs/README.md).

### ۳٫۲) فرانت — فیچر-محور

```
front/src/
├── app/        ← پوسته‌ها (Site/Auth/Panel)، مسیر، گارد، Provider
├── core/       ← HTTP، نشست، دسترسی، تم، i18n، خطا، ابزار
├── shared/     ← UI Kit، فرم، hook عمومی
├── features/   ← auth، care
└── config/     ← تنها محل خواندن env
```

جزئیات: [`front/docs/`](../front/docs/README.md).

## ۴) دامنهٔ ساخته‌شده (فیچر `Care`)

**موجودیت‌ها:** `Patient`, `Doctor`, `ClinicService`, `DoctorSchedule`,
`ClinicAppointment`.

**لایه‌ها:** پیکربندی EF، مخزن‌ها، ۱۴ UseCase (ایجاد/فهرست/ویرایش پزشک،
بیمار، خدمت؛ تنظیم/خواندن برنامهٔ حضور؛ تولید اسلات آزاد از برنامهٔ حضور؛
نوبت حضوری/آنلاین، فهرست روزانه، تاریخچهٔ بیمار، لغو) و کنترلر `api/care`.

**منطق نوبت (نخستین برش):**
- برنامهٔ حضور پزشک با قید **رد بازهٔ هم‌پوشان**.
- نوبت حضوری (`walkIn`) و رد تداخل.
- رزرو آنلاین با وضعیت `pendingPayment` + مهلت (`ExpiresAt`).
- بیمار با **رد موبایل تکراری**.

**فرانت — پنل منشی دسکتاپ‌اول:** روی UI Kit یکدست (`PageHeader`, `Card`,
`DataTable`, `Badge`, `Button`, `Field`, `Input`, `ConfirmDialog`) سوار است؛ سایدبار
عمودی (`NavList`) و کانتینر `max-w-[1400px]`. صفحه‌ها: نوبت‌ها (نوار آمار + فرم
walk-in + جدول با لغو تأییدشده)، صف پذیرش (بُرد «الان/در انتظار» با polling)،

> **صف زنده (SignalR):** تغییرات صف (ورود/صدا/شروع/پایان/غیبت) با `IQueueNotifier` روی `QueueHub` (`/hubs/queue`) به‌صورت push به گروه همان پزشک فرستاده می‌شود؛ فرانت با `useQueueLive` روی رویداد `queueChanged` کوئری صف را invalidate می‌کند و polling هر ۴ ثانیه به‌عنوان fallback باقی مانده است (ADR-035). همچنین ثبت/لغو/تغییرزمان/انقضای نوبت، اسلات‌های `/book` و انتخاب‌گر منشی را با `useSlotsLive` زنده تازه می‌کند (polling ۲۰ ثانیه fallback).
بیماران (لیست + جزئیات/پرونده/بالینی/تخصصی)، پزشکان (برنامهٔ حضور + استثناها)،
مالی (فاکتور/پرداخت/هزینه)، موجودی انبار، لیست انتظار، و گزارش (کارت KPI + نمودار
روند درآمد + عملکرد پزشکان). پنل منشی دسکتاپ‌محور و بازطراحی‌شده است.
جریان بیمار موبایل‌فرست در `/home`، `/book`، `/me` است و ورود پرسنل جدا در `/login`.

**آزمون:** بک‌اند **۱۷۰ تست** (دامنه + یکپارچگی روی TestServer: اسلات/رزرو، صف،
مالی، بالینی، پروندهٔ ساخت‌یافته، گزارش، تخصصی، کاتالوگ تخصص، لیست انتظار، موجودی،
تکرار نسخه و تداخل دارویی، ورود OTP end-to-end، ردِ مجوز ۴۰۳،
فایل) و فرانت **۳۹ تست** با vitest (تقویم شمسی، کامپوننت‌های UI، مرز خطای ری‌ست‌شونده،
هدایت نقش، و گارد «هر صفحهٔ lazy باید default export داشته باشد»). `npm run test`
در زنجیرهٔ `npm run check` است.

## ۵) امنیت و دسترسی (از چهارچوب)

- **احراز هویت:** JWT کوتاه‌عمر + Refresh چرخشی با تشخیص استفادهٔ مجدد،
  bcrypt، OTP ۶ رقمی هش‌شده با شمارش تلاش و محدودیت نرخ.
- **مجوز:** کلیدمحور؛ آینهٔ فرانت `core/access/permissions.js`؛
  `npm run check:permissions` سبز (**۵ مجوز، ۸ نقش**). مجوز `care.pii` شمارهٔ تماس بیمار را فقط برای ادمین/مدیر/پذیرش/صندوق‌دار آشکار می‌کند (پزشک/پرستار/حسابدار ⇒ پوشیده).
- **نقش‌ها:** `admin`, `manager`, `user` + نقش‌های کلینیکی `doctor`, `nurse`,
  `receptionist`, `cashier`, `accountant` با بستهٔ مجوز و تست ماتریس نقش.
- **قرارداد:** `ApiResponse<T>` + `correlationId` در همهٔ پاسخ‌ها؛ نگاشت استثنا
  به کد وضعیت.
- **محدودیت نرخ:** سراسری + `auth-strict` + `write-strict` + `upload-strict`.
- **داده:** حذف نرم با فیلتر سراسری، `RowVersion`، `AuditLog`.

جزئیات: [`SECURITY.md`](./SECURITY.md)، [`RATE-LIMITING.md`](./RATE-LIMITING.md)،
[`ERROR-HANDLING.md`](./ERROR-HANDLING.md).

## ۶) داده و مهاجرت‌ها

- EF Core 8 / SQL Server؛ **۱۴ مهاجرت** از `InitialClinic` تا `AddPatientEmergencyContact`
  (بالینی، صف، بهبود برنامهٔ حضور، مالی، اعلان، پروندهٔ ساخت‌یافته، تخصصی، کاتالوگ تخصص،
  لیست انتظار، موجودی، تکرار نسخه + قوانین تداخل).
- پول `decimal(18,2)`، زمان UTC، enum رشته‌ای، شناسه `Guid`.

راهنمای مهاجرت: [`backend/docs/DB-MIGRATIONS.md`](../backend/docs/DB-MIGRATIONS.md).

### حساب‌های نمونه (فقط Development)
`DbInitializer.SeedAsync` در محیط توسعه یک حساب برای هر نقش کلیدی با موبایل ثابت
می‌سازد تا جریان «شماره → OTP → پنل» کار کند (همه بستهٔ کارکنان `care.read`/`care.write`):

| نقش | موبایل |
|---|---|
| مدیر (`admin`) | `09120000001` |
| منشی / پذیرش (`receptionist`) | `09120000002` |
| پزشک (`doctor`) | `09120000003` |
| پرستار (`nurse`) | `09120000004` |
| صندوق‌دار (`cashier`) | `09120000005` |
| حسابدار (`accountant`) | `09120000006` |

مدیر همان حساب ایمیلی `admin@example.com` است که موبایل به آن وصل می‌شود.
در Development چون ملی‌پیامک بدون کلید روی Noop است، کد OTP در پاسخ `devCode` برمی‌گردد.
رگرسیون: `StaffSeedTests`.

## ۷) چندزبانگی

- i18next fa/en؛ نام‌فضاهای `common`, `auth`, `care`, `errors`, `shell`.
- `npm run check:i18n` سبز (**۲ زبان × ۵ نام‌فضا، ۴۵۹ کلید**).

## ۸) استقرار

Docker Compose (SQL Server + API + Nginx) و مسیر IIS.
جزئیات: [`DEPLOYMENT.md`](./DEPLOYMENT.md).

## ۹) کارهای باز (به ترتیب اولویت)

مطابق [`clinic-app-plan.md`](./clinic-app-plan.md) §۱۴ و §۱۷:

1. **موتور اسلات/رزرو:** ✅ تولید اسلات آزاد (`/api/care/doctors/{id}/slots` و
   `/api/public/doctors/{id}/availability`) + صفحهٔ `/book` با تقویم شمسی + رزرو
    آنلاین (hold) + کنترل ظرفیت اسلات + **پنل بیمار `/me`**
    (لینک `Patient↔User` با موبایل، `/api/me/appointments`). باقی: حذف/تغییر
    نوبت توسط بیمار و سیاست لغو.
2. **پرداخت:** ✅ مالی/صندوق: `Invoice`/`InvoiceItem`/`Payment`/`Expense` + کیف
   پول بیمار + API + صفحهٔ صندوق + تست. باقی: درگاه زرین‌پال واقعی و تأیید
   بیعانه (فعلی: پرداخت `online` در وضعیت pending، بدون درگاه).
3. **پیامک واقعی:** ✅ `MelipayamakSmsSender` (کانفیگ‌محور، `Sms:Melipayamak:*`) +
   `AppointmentReminderService` (یادآوری ۲۴س/۲س) + `SmsLog` + تست.
4. **نقش‌ها و پنل‌های کلینیکی:** ✅ نقش‌های `doctor`, `nurse`, `receptionist`,
   `cashier`, `accountant` + بستهٔ مجوز + آینهٔ فرانت + تست. باقی: مجوزهای
   ریزتر (مالکیت/مالی) و پنل اختصاصی هر نقش.
5. **پروندهٔ بالینی:** ✅ Encounter و Prescription (+ اقلام) + **پروندهٔ
   ساخت‌یافته** (`PatientAllergy`/`PatientCondition`/`PatientFamilyHistory`/
   `PatientAttachment` + `BloodType`) با API، پنل بیمار و تست. باقی: قالب چاپ نسخه.
 6. **صف پذیرش:** ✅ QueueTicket/QueueEvent با ماشین‌وضعیت، auto-defer، برد
    نمایشگر سالن عمومی (بدون PII)، polling در فرانت، و **تخمین زمان انتظار از
    روی شکایت** (`IConsultEstimator` ← Qwen/DeepSeek، fail-safe با fallback غیر-AI).
    باقی: اعلان پیامکی تکمیل‌شده با کلید واقعی.
7. **بهبود برنامهٔ حضور:** ✅ `CapacityPerSlot`, `IsPublished`, `ValidFrom/To` و
   `ScheduleException` (مرخصی/تعطیلی/شیفت اضافه) به موتور اسلات + پنل فرانت +
   تست اضافه شد. باقی: تکرار مرخصی، تقویم تعطیلات رسمی.
8. **گزارش و داشبورد:** ✅ `ReportController` (`/api/reports/dashboard|revenue|doctors`)
   با شمارش نوبت، روند درآمد، عملکرد پزشک و صفحهٔ `/clinic/reports` + تست.
 9. **ماژول‌های تخصصی:** ✅ دندون‌نگاری (روی ویزیت)، بارداری + ویزیت مراقبت، و
    گزارش سونوگرافی با API، پنل بیمار و تست. باقی: چارت گرافیکی دندان، الگوریتم
    محاسبهٔ خودکار هفته از LMP.
10. **کاتالوگ تخصص‌ها:** ✅ موجودیت `Specialty` + CRUD (`/api/care/specialties`) +
    فهرست عمومی (`/api/public/specialties`) + صفحهٔ `/clinic/specialties` + seed ۴
    تخصص + تست. جریان رزرو حالا «اول تخصص ← بعد پزشک» است و اعتبار تخصص از دیتابیس
    سنجیده می‌شود. باقی: انتخاب آیکون از پیکر (به‌جای تایپ نام).
11. **پنل پزشک:** ✅ لینک `User↔Doctor` (خودکار با موبایلِ تأییدشده + seed در
    محیط توسعه) + `GET /api/me/doctor` و `POST /api/me/doctor/link` + فیلد
    `StartedAtUtc` روی صف (تایمر ویزیت و محاسبهٔ مدت واقعی سمت سرور) + صفحهٔ
    `/doctor` با تایمر زنده و مقایسهٔ predicted/actual + تست. باقی: تایمر
    پیشرفته‌تر و لینک دستی توسط مدیر.

## ۱۰) یادداشت تاریخی

فضای‌نام‌ها و نام‌های پروژه هنوز `Clinic.*` هستند و بخش زیادی از مستندات
چارچوب (`CONVENTIONS`, `ERROR-HANDLING`, `SECURITY`, `RATE-LIMITING`, `TESTING`,
`DEPLOYMENT`، `backend/docs`, `front/docs`) **عمومی و معتبر**‌اند و از قالب
آمده‌اند. تصمیم‌های معماری مرتبط با دامنهٔ قبلی (پروتوتایپ، parity، seed دام)
در [`DECISIONS.md`](./DECISIONS.md) به‌عنوان تاریخی علامت‌گذاری شده‌اند.
