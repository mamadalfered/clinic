# قرارداد API — وضعیت جاری

> این سند **API واقعی همین اسکلت** را توصیف می‌کند (۱۶ کنترلر، ۹۹ عملیات).
> قرارداد مشترک (پوشش پاسخ، کد وضعیت، صفحه‌بندی) از چهارچوب تیم است و ثابت
> مانده. برنامهٔ عملیات‌های آیندهٔ کلینیک در
> [`../../docs/clinic-app-plan.md`](../../docs/clinic-app-plan.md) §۱۱ است.

## ۱) پوشش پاسخ

همهٔ پاسخ‌ها (به‌جز دریافت فایل و `/health*`) با `ApiResponse<T>`:

```json
{
  "success": true,
  "message": "…",
  "data": { "id": "…" },
  "errors": null,
  "correlationId": "…",
  "timestamp": "2026-12-13T10:00:00Z"
}
```

- `errors` فقط برای ۴۰۰ اعتبارسنجی پر می‌شود؛ `data` در خطا `null`.
- `correlationId` در همهٔ پاسخ‌ها هست.

## ۲) نگاشت استثنا به کد وضعیت

| نوع | کد |
| --- | --- |
| `AppValidationException` / `DomainException` | ۴۰۰ |
| `UnauthorizedException` | ۴۰۱ |
| `ForbiddenException` | ۴۰۳ |
| `NotFoundException` | ۴۰۴ |
| `ConcurrencyException` | ۴۰۹ |
| بدنهٔ بزرگ | ۴۱۳ |
| Rate Limit | ۴۲۹ (+ `Retry-After`) |
| سایر | ۵۰۰ / ۵۰۳ |

جزئیات: [`docs/ERROR-HANDLING.md`](../../docs/ERROR-HANDLING.md).

## ۳) صفحه‌بندی و قواعد

- `page` از ۱ (پیش‌فرض ۱)، `pageSize` پیش‌فرض ۲۰ و سقف ۱۰۰.
- `PagedResult<T>`: `items, totalCount, page, pageSize, totalPages, hasPrevious, hasNext, facets?`.
- نام فیلدها camelCase؛ تاریخ ISO-8601 UTC با `Z`؛ enum رشتهٔ کلید؛ شناسه `Guid`.
- پیام‌های سیستمی با `Accept-Language` (`fa` پیش‌فرض، `en`) ترجمه می‌شوند.
- سلامت: `/health/live` و `/health`.

## ۴) عملیات‌ها

### `AuthController` — `/api/auth` (۹)

| روش | مسیر | دسترسی | نکته |
| --- | --- | --- | --- |
| POST | `/login` | AllowAnonymous | ایمیل/رمز (بوت‌استرپ ادمین/مدیر) |
| POST | `/refresh` | AllowAnonymous | چرخش Refresh + تشخیص استفادهٔ مجدد |
| POST | `/logout` | Authorize | ابطال نشست؛ `allDevices` همهٔ دستگاه‌ها |
| GET | `/me` | Authorize | پروفایل کاربر جاری |
| PUT | `/me` | Authorize | تغییر فیلدهای غیرحساس؛ حساس → صف |
| POST | `/otp/request` | AllowAnonymous | کد ۶ رقمی (هش، ۱۲۰ ثانیه، ۵ تلاش) |
| POST | `/otp/verify` | AllowAnonymous | مصرف یک‌باره؛ کاربر بدون نقش می‌سازد |
| POST | `/complete-profile` | Authorize | انتخاب نقش + نام پس از OTP |
| GET | `/roles` | AllowAnonymous | نقش‌های قابل انتخاب خودکار |

### `CareController` — `/api/care` (۱۸) — `[Authorize]`

| روش | مسیر | مجوز دامنه |
| --- | --- | --- |
| GET | `/patients?search=` | `care.read` |
| POST | `/patients` | `care.write` |
| GET | `/patients/{id:guid}/history` | `care.read` |
| GET | `/doctors?specialty=` | `care.read` |
| POST | `/doctors` | `care.write` |
| PUT | `/doctors/{id:guid}` | `care.write` |
| GET | `/doctors/{id:guid}/schedule` | `care.read` |
| PUT | `/doctors/{id:guid}/schedule` | `care.write` |
| GET | `/doctors/{id:guid}/slots?date=YYYY-MM-DD` | `care.read` |
| GET | `/services?specialty=` | `care.read` |
| POST | `/services` | `care.write` |
| GET | `/appointments?doctorId=&date=` | `care.read` |
| POST | `/appointments` | `care.write` |
| POST | `/appointments/{id:guid}/cancel` | `care.write` |
| GET | `/patients/{id:guid}/encounters` | `care.read` |
| POST | `/patients/{id:guid}/encounters` | `care.write` |
| GET | `/encounters/{id:guid}/prescriptions` | `care.read` |
| POST | `/encounters/{id:guid}/prescriptions` | `care.write` |

> کنترل کلاس بر پایهٔ احراز هویت است؛ کلیدهای `care.read` / `care.write` در
> کاتالوگ مجوز و آینهٔ فرانت ثبت‌اند و مالکیت/قاعده در UseCase بررسی می‌شود.

### `FilesController` — `/api/files` (۳)

| روش | مسیر | Policy |
| --- | --- | --- |
| POST | `/` | `Perm:files.upload` |
| GET | `/{id:guid}` | AllowAnonymous (تحویل با کنترل دسترسی) |
| DELETE | `/{id:guid}` | `Perm:files.upload` |

### `SiteConfigController` (۲)

| روش | مسیر | دسترسی |
| --- | --- | --- |
| GET | `/api/site/config` | AllowAnonymous |
| GET | `/api/geo-country` | AllowAnonymous |

### `PublicCareController` — `/api/public` (۶) — AllowAnonymous

مسیرهای عمومی بیمار برای رزرو آنلاین و نمایشگر سالن.

| روش | مسیر | نکته |
| --- | --- | --- |
| GET | `/specialties` | کاتالوگ تخصص‌های فعال |
| GET | `/doctors?specialty=` | پزشکان فعال |
| GET | `/services?specialty=` | خدمات فعال |
| GET | `/doctors/{id:guid}/availability?date=YYYY-MM-DD` | اسلات آزاد (ISO-UTC + برچسب محلی) |
| POST | `/appointments` | رزرو آنلاین؛ `write-strict`؛ قیمت/بیعانه از سرور؛ با بیعانه → `pendingPayment` + hold |
| GET | `/queue/{doctorId:guid}` | برد نمایشگر سالن (بدون دادهٔ شخصی) |

### `QueueController` — `/api/queue` (۷) — `[Authorize]`

صف پذیرش. مجوز `care.read`/`care.write` در UseCase.

| روش | مسیر | مجوز |
| --- | --- | --- |
| GET | `/{doctorId:guid}` | `care.read` |
| POST | `/{doctorId:guid}/enqueue` | `care.write` |
| POST | `/{doctorId:guid}/call-next` | `care.write` |
| POST | `/tickets/{id:guid}/checkin` | `care.write` |
| POST | `/tickets/{id:guid}/start` | `care.write` |
| POST | `/tickets/{id:guid}/finish` | `care.write` |
| POST | `/tickets/{id:guid}/absent` | `care.write` |

### `MeController` — `/api/me` (۳) — `[Authorize]`

| روش | مسیر | نکته |
| --- | --- | --- |
| GET | `/appointments` | نوبت‌های بیمارِ واردشده (پرونده با موبایل claim پیدا/لینک می‌شود) |
| GET | `/doctor` | رکورد پزشکِ متصل به حساب جاری (با UserId؛ در نبود لینک، خودکار با موبایل تأییدشده لینک می‌شود؛ در غیر این صورت ۴۰۴) |
| POST | `/doctor/link` | لینک حساب جاری به پزشکی که شماره‌اش با موبایل تأییدشدهٔ کاربر یکی است |

### `ScheduleExceptionController` (۳) — `[Authorize]`

| روش | مسیر | مجوز |
| --- | --- | --- |
| GET | `/api/care/doctors/{doctorId:guid}/exceptions` | `care.read` |
| POST | `/api/care/doctors/{doctorId:guid}/exceptions` | `care.write` |
| DELETE | `/api/care/exceptions/{id:guid}` | `care.write` |

### `ClinicSpecialtiesController` — `/api/care/specialties` (۴) — `[Authorize]`

مدیریت کاتالوگ تخصص‌ها. حذف فقط وقتی مجاز است که هیچ پزشک/خدمتی به تخصص متصل نباشد (در غیر این صورت `400` و پیشنهاد غیرفعال‌سازی).

| روش | مسیر | مجوز |
| --- | --- | --- |
| GET | `/api/care/specialties` | `care.read` |
| POST | `/api/care/specialties` | `care.write` |
| PUT | `/api/care/specialties/{id:guid}` | `care.write` |
| DELETE | `/api/care/specialties/{id:guid}` | `care.write` |

### `BillingController` — `/api/billing` (۵) — `[Authorize]`

| روش | مسیر | مجوز |
| --- | --- | --- |
| GET | `/patients/{patientId:guid}/invoices` | `care.read` |
| POST | `/patients/{patientId:guid}/invoices` | `care.write` |
| POST | `/patients/{patientId:guid}/payments` | `care.write` |
| GET | `/expenses` | `care.read` |
| POST | `/expenses` | `care.write` |

> مبلغ فاکتور/پرداخت سمت سرور محاسبه و اعتبارسنجی می‌شود. پرداخت `credit` از
> کیف پول بیمار کم می‌کند؛ پرداخت بیعانهٔ آنلاین، نوبت `pendingPayment` را تأیید
> می‌کند. درگاه واقعی (زرین‌پال) در فاز بعد به `Payment` (online) وصل می‌شود.

> `PUT /api/care/doctors/{id}/schedule` حالا `capacityPerSlot`, `isPublished`,
> `validFrom`, `validTo` را می‌پذیرد (تاریخ‌ها `YYYY-MM-DD` میلادی).

### `PatientRecordController` — `/api/care/patients` (۱۰) — `[Authorize]`

| روش | مسیر | مجوز |
| --- | --- | --- |
| GET | `/{id:guid}/summary` | `care.read` |
| PUT | `/{id:guid}/blood-type` | `care.write` |
| POST | `/{id:guid}/allergies` | `care.write` |
| DELETE | `/allergies/{allergyId:guid}` | `care.write` |
| POST | `/{id:guid}/conditions` | `care.write` |
| DELETE | `/conditions/{conditionId:guid}` | `care.write` |
| POST | `/{id:guid}/family-history` | `care.write` |
| DELETE | `/family-history/{historyId:guid}` | `care.write` |
| POST | `/{id:guid}/attachments` | `care.write` |
| DELETE | `/attachments/{attachmentId:guid}` | `care.write` |

> `summary` مشخصات + آلرژی‌ها + بیماری‌های فعال + سابقهٔ خانوادگی + پیوست‌ها را یک‌جا
> برمی‌گرداند (برای هشدار بالینی پزشک). `attachments` فقط پیوند فایل موجود
> (`MediaFile`) به بیمار است؛ آپلود فایل از `/api/files`.

### `ReportController` — `/api/reports` (۳) — `[Authorize]`

| روش | مسیر | مجوز |
| --- | --- | --- |
| GET | `/dashboard?fromUtc&toUtc` | `care.read` |
| GET | `/revenue?fromUtc&toUtc` | `care.read` |
| GET | `/doctors?fromUtc&toUtc` | `care.read` |

> فقط‌خواندنی و تجمیعی. بازهٔ اختیاری؛ پیش‌فرض ۳۰ روز گذشته. درآمد = جمع
> پرداخت‌های `paid`، هزینه = جمع `Expense`، سود = درآمد − هزینه.

### `SpecialtyController` (۱۰) — `[Authorize]`

| روش | مسیر | مجوز |
| --- | --- | --- |
| GET/POST | `/api/care/encounters/{encounterId:guid}/dental` | `care.read`/`care.write` |
| DELETE | `/api/care/dental/{id:guid}` | `care.write` |
| GET/POST | `/api/care/patients/{patientId:guid}/pregnancies` | `care.read`/`care.write` |
| POST | `/api/care/pregnancies/{pregnancyId:guid}/visits` | `care.write` |
| PUT | `/api/care/pregnancies/{pregnancyId:guid}/status` | `care.write` |
| GET/POST | `/api/care/patients/{patientId:guid}/ultrasound` | `care.read`/`care.write` |
| DELETE | `/api/care/ultrasound/{id:guid}` | `care.write` |

> ماژول‌های تخصصی: دندون‌نگاری (روی ویزیت)، بارداری + ویزیت مراقبت، و گزارش
> سونوگرافی (روی بیمار). اعتبارها در دامنه (شمارهٔ دندان ۱..۳۲، هفتهٔ بارداری
> ۰..۴۵، ضربان جنین ۴۰..۲۲۰، EDD≥LMP).

### `WaitlistController` (۴) — `[Authorize]`

| روش | مسیر | مجوز |
| --- | --- | --- |
| GET | `/api/care/waitlist?doctorId=&onlyActive=` | `care.read` |
| POST | `/api/care/waitlist` | `care.write` |
| PUT | `/api/care/waitlist/{id:guid}/status` | `care.write` |
| DELETE | `/api/care/waitlist/{id:guid}` | `care.write` |

### `InventoryController` (۴) — `[Authorize]`

| روش | مسیر | مجوز |
| --- | --- | --- |
| GET | `/api/care/inventory?category=&onlyActive=&onlyLow=` | `care.read` |
| POST | `/api/care/inventory` | `care.write` |
| PUT | `/api/care/inventory/{id:guid}` | `care.write` |
| PUT | `/api/care/inventory/{id:guid}/stock` | `care.write` |

### `PrescriptionExtrasController` (۴) — `[Authorize]`

| روش | مسیر | مجوز |
| --- | --- | --- |
| PUT | `/api/care/prescriptions/{rxId}/items/{itemId}/refill` | `care.write` |
| POST | `/api/care/drug-interactions/check` | `care.read` |
| GET | `/api/care/drug-interactions` | `care.read` |
| POST | `/api/care/drug-interactions` | `care.write` |

> گزارش: `GET /api/reports/appointments` روند روزانهٔ نوبت (total/completed/cancelled)
> برای sparkline اضافه شد. تداخل دارویی هنگام صدور نسخه به‌صورت هشدار غیربلاک‌کننده
> در `prescription.interactions` برگردانده می‌شود.

### عملیات تکمیلی اضافه‌شده (این پاس)

| روش | مسیر | مجوز |
| --- | --- | --- |
| PUT | `/api/care/appointments/{id}/reschedule` | `care.write` (اسلات مقصد باید آزاد باشد) |
| PUT | `/api/care/patients/{id}/emergency-contact` | `care.write` |
| GET | `/api/care/patients/{id}/medications` | `care.read` (تاریخچهٔ دارویی cross-encounter) |

> **PII:** `care.pii` (ادمین/مدیر/پذیرش/صندوق‌دار) شمارهٔ بیمار را آشکار می‌کند؛
> بقیهٔ نقش‌ها در فهرست بیماران/نوبت‌ها/خلاصه، موبایل را به‌صورت `•••` می‌گیرند.
> **تخمین انتظار:** `queue.waiting[].estimatedWaitMinutes` از میانگین متحرک مدت ویزیت.

## ۵) افزودن عملیات تازه (قاعده)

1. Core → Application → Infrastructure → EndPoints (قاعدهٔ وابستگی).
2. کلید مجوز تازه هم‌زمان در `PermissionKeys.cs` و
   `front/src/core/access/permissions.js`؛ سپس `npm run check:permissions`.
3. همین سند + `docs/SECURITY.md` و، در صورت اثر، `front/docs/API-LAYER.md`.
4. تست دامنه/یکپارچگی + `dotnet test`.
