# مدیریت خطا در بک‌اند

## ۱) اصل

کنترلر هیچ `try/catch` ندارد. همهٔ استثناها به `GlobalExceptionMiddleware`
می‌رسند و آن‌ها را به `ApiResponse` + کد وضعیت نگاشت می‌کند.

```
UseCase ──throw──▶ GlobalExceptionMiddleware ──▶ { success:false, message, errors, correlationId }
```

## ۲) انواع استثنا (Core)

| کلاس | کد | کجا پرتاب می‌شود |
| --- | --- | --- |
| `UnauthorizedException` | 401 | اعتبارنامهٔ نامعتبر، Refresh نامعتبر |
| `AppValidationException` | 400 | شکل ورودی، شناسهٔ خالی |
| `DomainException` | 400 | گذار وضعیت نامجاز |
| `ForbiddenException` | 403 | مالکیت/دسترسی |
| `NotFoundException` | 404 | رکورد ناموجود |
| `ConcurrencyException` | 409 | `DbUpdateConcurrencyException` در UnitOfWork |
| `ServiceUnavailableException` | 503 | سرویس بیرونی/DB در دسترس نیست |

`ArgumentException` → 400 با پیام عمومی؛ `InvalidOperationException` و سایر →
500. **هیچ‌کدام** متن خام را به کاربر نمی‌برند.

> ⚠️ اگر نوع استثنای جدید اضافه کردی و نگاشت فراموش شد، کاربر به‌جای ۴۰۴/۴۰۳
> «خطای سرور» می‌بیند و لاگ هم Warning نیست. تست نگاشت را در
> `Tests` اضافه کن یا حداقل دستی بررسی کن.

## ۳) اعتبارسنجی

- FluentValidation با `AddFluentValidationAutoValidation` اجرا می‌شود؛ خطاها
  به‌شکل `ValidationException` می‌رسند و Middleware آن‌ها را به ۴۰۰ + `errors`
  تبدیل می‌کند.
- `AppValidationException` برای خطاهای دستی UseCase است (مثلاً وضعیت نامعتبر
  در Query).
- پیام‌ها یکتا و کوتاه؛ `Distinct()` در Middleware جلوی تکرار را می‌گیرد.

## ۴) خطای احراز/مجوز

- ۴۰۱ احراز هویت: در `JwtBearerEvents.OnChallenge` با پیام یکسان
  «احراز هویت لازم است یا توکن منقضی شده است.» — هرگز تفکیک «توکن منقضی» از
  «توکن نامعتبر» به کلاینت. متن از منابع می‌آید و با زبان درخواست عوض
  می‌شود (§۱۰).
- ۴۰۳ مجوز: `OnForbidden` + `ApiResponseHelper.Forbidden()`.
- این دو رویداد در `JwtBearerEvents` هستند، نه Middleware؛ چون Challenge/
  Forbidden توسط خود ASP.NET تولید می‌شود.
- رد دسترسی (۴۰۱/۴۰۳) در `AuditLogs` با اقدام `access-denied` ثبت می‌شود
  (best-effort).

## ۵) خطای هم‌زمانی

`UnitOfWork.SaveChangesAsync` استثنای EF را به `ConcurrencyException` ترجمه
می‌کند → ۴۰۹. پیام به کاربر می‌گوید «صفحه را بازخوانی کنید»؛ تلاش دوبارهٔ
خودکار در فرانت وجود ندارد.

## ۶) خطای Rate Limit

`OnRejected` پاسخ ۴۲۹ با `ApiResponse` و `Retry-After` می‌سازد. استثنا نیست،
پس به Middleware نمی‌رسد.

## ۷) خطای ۵۰۰

- متن کامل + stack در لاگ (`LogError`).
- در Development، فیلد `details` (متن استثنا) در پاسخ می‌آید تا دیباگ راحت‌تر
  باشد؛ در Production `details=null`.
- `CorrelationId` در پاسخ و لاگ یکی است.

## ۸) چه چیزی را در پیام خطا نگذاریم

- نام جدول/ستون، رشتهٔ اتصال، مسیر فایل، نام کلاس داخلی.
- وجود/عدم وجود ایمیل یا شمارهٔ کاربر.
- جزئیات سیاست مجوز («تو Claim perm:files.manage نداری»).
- متن خام Exceptionهای کتابخانه‌ای.

## ۹) الگوی استفاده در UseCase

```csharp
var file = await _files.GetByIdAsync(id, ct)
           ?? throw new NotFoundException("فایل موردنظر پیدا نشد.");

// فایل خصوصی: مالک یا دارندهٔ files.manage
if (!file.IsPublic && !canManageAll && !file.IsOwnedBy(user.UserId ?? Guid.Empty))
    throw new ForbiddenException("به این فایل دسترسی ندارید.");
```

## ۱۰) زبان پیام‌ها (i18n)

- `app.UseRequestLocalization()` پیش از `GlobalExceptionMiddleware` اجرا
  می‌شود و زبان را از `Accept-Language` می‌خواند؛ پیش‌فرض `fa` و زبان‌های
  پشتیبانی‌شده `fa`/`fa-IR`/`en`/`en-US` هستند. مقدار ناشناخته نادیده
  گرفته می‌شود (به پیش‌فرض برمی‌گردد) و خطا تولید نمی‌کند.
- منابع: `4.EndPoints/Clinic.API/Resources/Localization/SharedResource.resx`
  (فارسی = زبان خنثی) و `SharedResource.en.resx` (انگلیسی). کلیدها:
  `api.success`, `api.created`, `api.unauthorized`, `api.forbidden`,
  `api.invalidModel`, `api.invalidRequest`, `api.unexpected`,
  `api.rateLimited`.
- `ApiResponseHelper` در لایهٔ Application به `IStringLocalizer` دسترسی ندارد؛
  در `Program.cs` با `ApiResponseHelper.UseLocalizer(...)` به منابع وصل
  می‌شود. پیام پیش‌فرض `Success`/`Created`/`Unauthorized`/`Forbidden` با زبان
  درخواست ترجمه می‌شود. اگر تزریق نشود (تست واحد)، متن فارسی قبلی برمی‌گردد.
  همین فراخوانی، `Clinic.Core.Common.Localization.UserMessages` را هم وصل
  می‌کند؛ موجودیت‌های Core چون به Application دسترسی ندارند، پیام‌های
  کاربرپسند خود را با `UserMessages.Get("auth.*")` می‌سازند و بدون تزریق
  (تست دامنه) همان متن فارسی قبلی را برمی‌گردانند.
- فرانت هدر را در `front/src/core/api/http.js` از `i18n.language` روی هر
  درخواست می‌گذارد؛ زبان بدون ریلود عوض می‌شود، پس هدر نمی‌تواند ثابت بماند.
- پیام‌های صریح فیچرها به‌تدریج مهاجرت می‌کنند. **فیچر Auth انجام شده
  (2026-11-09):** استثناهای UseCase، متن Validatorها، پیام موفقیت
  `AuthController`/`UsersController` و پیام‌های `User`/`SensitiveChangeRequest`
  با کلیدهای `auth.*`. **Company/Farm هم انجام شد:** استثناهای
  `CompanyCommands`/`CompanyQueries`/`FarmUseCases`/`FarmAccess`، اعتبارسنجی
  موجودیت‌های `Company`/`Farm` با کلیدهای `company.*`/`farm.*` و قالب‌های
  مشترک `validation.textMinLength`/`textMaxLength`/`valueMaxLength`، و پیام
  موفقیت `CompaniesController`/`FarmsController`. **Products هم انجام شد:**
  UseCaseهای محصول/سند/استعلام/دسترسی، موجودیت‌های `Product`/`ProductDoc`/
  `ProductDocAccess`/`ProductQuote` با کلیدهای `product.*` و قالب
  `validation.textLengthRange`، و پیام موفقیت `ProductsController` (از ۲۰۲۶-۱۲-۰۲
  پیام‌های استعلام و مستندات به `QuotesController`/`ProductDocsController` منتقل
  شده‌اند — همان کلیدها، فقط فایل جدا؛ ر.ک.
  [`CODING-RULES.md`](./CODING-RULES.md) §۹٫۱). **Checklists
  هم انجام شد:** UseCaseهای قالب/آیتم/اجرا، موجودیت‌های `Checklist`/
  `ChecklistItem`/`ChecklistRun`/`ChecklistRunAnswer` با کلیدهای `checklist.*` و
  پیام موفقیت `ChecklistsController`. **Jobs هم انجام شد:** UseCaseهای آگهی/
  رزومه/درخواست/نشان‌شده، موجودیت‌های `Job`/`Resume`/`JobApplication`/
  `SavedJob` با کلیدهای `job.*` و پیام موفقیت `JobsController`. **Requests/Support
  هم انجام شد:** UseCaseهای درخواست خدمت/آگهی، تیکت، شکایت، دیدگاه و نشان‌شده،
  موجودیت‌های `ServiceRequest`/`AdRequest`/`Ticket`/`TicketReply`/`Complaint`/
  `Review`/`Favorite` با کلیدهای `support.*` (به‌علاوهٔ `ad.notFound`/
  `ad.notOwned` مشترک با فیچر Ads) و پیام موفقیت `SupportController`. **Content
  هم انجام شد:** UseCaseهای مقاله/دیدگاه/استوری/بنر/ویدئو/دوره/درس،
  موجودیت‌های `Article`/`ArticleComment`/`Story`/`Banner`/`Video`/`Course`/
  `Lesson` با کلیدهای `content.*` و پیام موفقیت `ContentController`. **Providers
  هم انجام شد:** UseCaseهای پروفایل ارائه‌دهنده/خدمت/نوبت، موجودیت‌های
  `ServiceProvider`/`ServiceOffering`/`Appointment` با کلیدهای `provider.*` و
  پیام موفقیت `ProvidersController`. **Ads+Expo هم انجام شد:** UseCaseهای آگهی
  و نمایشگاه/غرفه، موجودیت‌های `Ad`/`Exhibition`/`Booth` با کلیدهای `ad.*`
  (به‌علاوهٔ دو کلید مشترک قبلی) و `expo.*` و پیام موفقیت `AdsExpoController`.
  **Billing هم انجام شد:** UseCaseهای پلن/سفارش/فاکتور، موجودیت‌های
  `Plan`/`Order`/`Invoice` با کلیدهای `billing.*` و پیام موفقیت
  `BillingController`. **Chat هم انجام شد:** UseCaseهای گفت‌وگو/پیام/اعلان،
  موجودیت‌های `Conversation`/`ChatMessage`/`Notification` با کلیدهای `chat.*`
  و پیام موفقیت `ChatController`. **Livestock هم انجام شد:** UseCaseهای
  ثبت/ویرایش/حذف دام و موجودیت `Animal` با کلیدهای `livestock.*` و پیام
  موفقیت `LivestockController`. **Files هم انجام شد:** UseCaseهای
  آپلود/دریافت/حذف و موجودیت `MediaFile` با کلیدهای `file.*` و پیام موفقیت
  `FilesController`. **Cms هم انجام شد:** موجودیت‌های `StaticPage`/`FaqItem`/
  `ContactMessage` با کلیدهای `cms.*` (عنوان/متن ورودی ترجمه نمی‌شود).
  **Admin هم انجام شد:** UseCaseهای تخصیص نقش/تغییر وضعیت/خلاصهٔ گزارش و
  `AdminController` با کلیدهای `admin.*`؛ لاگ حسابرسی و `AppName` ترجمه
  نمی‌شود. **Finance هم انجام شد:** موجودیت `Payout`، UseCaseهای خلاصه/
  تراکنش/درخواست تسویه و `FinanceController` با کلیدهای `finance.*`؛ عنوان
  تراکنش تولیدی سامانه ترجمه می‌شود، یادداشت کاربر نه. **Dictionary+Site هم
  انجام شد:** اعتبارسنجی `Category`/`City`/`Province`، نوع دسته، جست‌وجوی
  سراسری و پیام‌های موفقیت `SiteController` با کلیدهای `dictionary.*`/
  `site.*`؛ نام استان/شهر/دسته (دادهٔ مرجع) ترجمه نمی‌شود.
  همهٔ فیچرهای اصلی مهاجرت شدند؛ باقی‌مانده فقط لاگ داخلی/حسابرسی و برچسب
  نقش/وضعیت در پاسخ‌هاست. برای هر پیام جدید user-facing، متن را
  hardcode نکن؛ کلید در `SharedResource` بساز و از
  `ApiResponseHelper.Localize` (Application/API، با
  آرگومان اختیاری) یا `UserMessages.Get` (Core، با آرگومان اختیاری) استفاده
  کن. لاگ حسابرسی داخلی و `details` توسعه ترجمه نمی‌شوند.
- محتوای دیتابیس (نام استان، عنوان آگهی، متن پیام) هرگز ترجمه نمی‌شود؛ فقط
  پیام‌های سیستمی و برچسب‌ها.

## ۱۱) آزمون

- تست دامنه: استثنای درست با پیام معنادار پرتاب شود.
- تست یکپارچگی (پیشنهاد): بدون توکن ۴۰۱، توکن کاربر عادی برای رکورد دیگران
  ۴۰۳، شناسهٔ ناموجود ۴۰۴، بدنهٔ نامعتبر ۴۰۰، و شکل `ApiResponse` بررسی شود.
