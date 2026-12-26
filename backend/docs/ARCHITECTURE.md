# معماری بک‌اند

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

## ۱) لایه‌ها و مسئولیت‌ها

### `1.Core` — دامنه

- `Common/BaseEntity`: `Id`, `CreatedAt`, `UpdatedAt`, `IsDeleted`, `DeletedAt`.
- `Common/Security/PermissionKeys`: کاتالوگ مجوز + نگاشت نقش.
- `Entities/AuditLog`: رکورد حسابرسی.
- `Features/<X>/Entities`: موجودیت‌ها با رفتار دامنه (مثل `MediaFile.Create/SoftDelete`).
- `Interfaces/Repositories`: قرارداد مخزن/UnitOfWork (بدون EF).
- `Interfaces/Services`: `ITokenService`, `IPasswordHasher`, `IAuditLogService`, `ICurrentUser`.
- `Exceptions`: انواع استثنا با معنای HTTP (بدون ارجاع به ASP.NET).

**ممنوع:** `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore.*`, `IConfiguration`.

### `2.Application` — کاربرد

- `Common/DTOs/ApiResponse<T>` و `ApiResponseHelper`.
- `Common/Pagination`: `PagedRequest` (clamp page/pageSize) و `PagedResult`.
- `Features/<X>/DTOs`: ورودی/خروجی API.
- `Features/<X>/Validators`: FluentValidation.
- `Features/<X>/UseCases`: یک کلاس برای یک عملیات؛ مالک `SaveChanges`.
- `Features/<X>/<X>ServiceRegistration`: ثبت DI همان فیچر.

**ممنوع:** EF Core، `HttpContext`، `IConfiguration`.

### `3.Infrastructure` — زیرساخت

- `Persistence/AppDbContext` + `Configurations` + `Migrations` + `DbInitializer`.
- `Common/Repositories`: پیاده‌سازی مخازن، `UnitOfWork`.
- `Common/Services/AuditLogService`.
- `Features/Auth/Services`: `JwtTokenService`, `BcryptPasswordHasher`.
- `DependencyInjection/InfrastructureServiceRegistration`.

### `4.EndPoints` — ورودی

- `Program.cs`: پیکربندی، اعتبارسنجی تنظیمات، DI، Pipeline.
- `Controllers`: نازک؛ فقط Claim → UseCase → پاسخ.
- `Middleware`: Correlation، SecurityHeaders، GlobalException.
- `Authorization`: `PermissionRequirement/Handler` + `AddPermissionPolicies`.
- `Common`: `ControllerExtensions`, `HttpUserContext`, `EnvFile`, `ProductionConfigurationValidator`.

## ۲) جریان درخواست

```
HTTP → CorrelationId → SecurityHeaders → GlobalException
     → HttpsRedirect → RateLimiter → CORS → Authentication → Authorization
     → Controller → UseCase → Repository ─┐
                                          ├─ SaveChanges (UnitOfWork)
                                          └─ AuditLog (best-effort)
     → ApiResponse → JSON
```

نکات ترتیب:

- `GlobalException` باید **بعد از** Correlation و SecurityHeaders و **قبل از**
  بقیه باشد تا خطای همه را بگیرد و هدرها حفظ شوند.
- `UseCors` قبل از `UseAuthentication` است تا پاسخ ۴۰۱ هم هدر CORS داشته باشد.
- RateLimiter بعد از HttpsRedirect است؛ درخواست ریدایرکت‌شده سهمیه مصرف نمی‌کند.

## ۳) ثبت وابستگی‌ها

- `builder.Services.AddApplication()` → UseCaseها و Validatorها.
- `builder.Services.AddInfrastructure(configuration)` → DbContext، مخازن، سرویس‌ها.
- مجوزها: `AddPermissionPolicies()` یک Policy برای هر کلید می‌سازد
  (`Perm:<key>`) و `PermissionAuthorizationHandler` Claim `perm` را بررسی می‌کند.
- `ICurrentUser` در API با `HttpUserContext` پیاده می‌شود (تنها جایی که
  `HttpContext` دیده می‌شود).

## ۴) مرز تراکنش

- هر UseCase یک عملیات = یک `SaveChangesAsync`.
- برای چند ذخیرهٔ مرتبط: `BeginTransactionAsync` → `SaveChanges`ها →
  `CommitTransactionAsync`؛ در `catch` → `RollbackTransactionAsync`.
- مخزن هرگز `SaveChanges` نمی‌زند؛ اگر زد، UseCase نمی‌تواند عملیات را اتمیک
  کند و تست‌ها غیرقابل‌پیش‌بینی می‌شوند.

## ۵) جایی که کد را می‌گذاری

| نیاز | مکان |
| --- | --- |
| قاعدهٔ «حجم فایل از سقف گونه بیشتر نباشد» | `MediaFile.Create` (دامنه) |
| قاعدهٔ «فقط مالک ویرایش کند» | UseCase (به داده وابسته) |
| «عنوان حداقل ۳ کاراکتر» در ورودی API | Validator (Application) |
| «این کاربر مجوز حذف دارد» | Policy در Controller |
| «همهٔ اقلام خودش را ببیند» | کوئری در مخزن با `OwnerId` |
| نگاشت موجودیت به DTO | Mapper فیچر |
| لاگ/حسابرسی | UseCase (رویداد کسب‌وکار) یا Middleware (امنیتی) |
| پاسخ HTTP | `ControllerExtensions` |

## ۶) الگوی فیچر

```
Features/Notes/
├── DTOs/NoteDtos.cs
├── Validators/NoteValidators.cs
├── UseCases/CreateNoteUseCase.cs ...
├── NoteMapper.cs
└── NotesServiceRegistration.cs
```

هر فیچر مستقل است؛ حذف یک فیچر نباید فیچر دیگر را بشکند (به‌جز Registration
و `AppDbContext`).
## ۷) قاعدهٔ ساختار (اجباری)

1. **هیچ فایل تجمیعی** `*Feature.cs` در ریشهٔ فیچر Application نباشد؛ DTOها در
   `DTOs/`، هر UseCase در فایل خودش، Mapper و Registration جدا.
2. `Validators/` وقتی معنا دارد که قاعدهٔ ورودی از دامنه جدا باشد (طول/الگو)؛
   قاعدهٔ وابسته به داده در UseCase می‌ماند.
3. کنترلرها نازک‌اند: **سقف ۲۲۰ خط** برای هر کنترلر؛ بیشتر یعنی منطق به
   UseCase منتقل نشده.
4. `1.Core/Features/<Name>/` فقط `Entities/` و `Interfaces/` دارد.
5. نام فیچر در Core و Application یکی باشد.
   **استثنای پذیرفته‌شده:** `Requests` در Core ↔ `Support` در Application.
   دلیل: نام کامل تایپ‌ها به‌صورت رشته در `ModelSnapshot` و فایل‌های Designer
   مهاجرت‌ها ثبت شده است (`Clinic.Core.Features.Requests.Entities.AdRequest`)؛
   تغییر namespace باعث می‌شود EF آن را «حذف موجودیت قدیم + ساخت موجودیت جدید»
   ببیند و مهاجرت بعدی جدول‌ها را drop/create کند. یکسان‌سازی فقط همراه با
   مهاجرت نگه‌دارندهٔ داده (rename صریح جدول‌ها) مجاز است. تا آن زمان این
   هشدار در `check-backend-structure.mjs` باقی می‌ماند و نباید «خطا» شمرده شود.
6. **صفحه‌بندی در مرز UseCase ترجمه می‌شود:** مخزن‌ها `skip/take` می‌گیرند،
   درخواست `page/pageSize` دارد. UseCase باید
   `skip = (page - 1) * pageSize` را حساب کند و `page` را خام پاس ندهد؛
   خطای واقعی: فهرست نمایشگاه صفحهٔ اول را خالی برمی‌گرداند (total درست،
   items صفر). رگرسیون: `Tests/Clinic.Tests/Application/ExpoPaginationTests.cs`. این قاعده در `check-backend-structure.mjs` هم اجرا می‌شود: پاس‌دادن `page` خام به `ListAsync` خطای ساختار است.
7. اجرا: `node scripts/check-backend-structure.mjs` — **همهٔ ۱۹ فیچر** اکنون
   `DTOs/` + `UseCases/` + Mapper + Registration دارند (فایل تجمیعی صفر).
   دو استثنای ثبت‌شده در
   [`scripts/backend-structure-baseline.json`](../../scripts/backend-structure-baseline.json)
   فقط طول کنترلرهای `ContentController` و `SupportController` است (≈۲۹۰ خط،
   اکشن‌های نازک)؛ هر فیچر تازه باید از همان ابتدا چیدمان کامل داشته باشد.
