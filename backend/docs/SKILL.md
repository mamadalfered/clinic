---
name: clinic-backend
description: Build, extend, review or document the Clinic backend — .NET 8 ASP.NET Core with four projects (Core / Application / Infrastructure / EndPoints), feature-first folders, thin controllers, UseCases owning transactions, EF Core 8 + SQL Server, JWT access/refresh, permission policies, Serilog, rate limiting, soft delete and RowVersion. Includes recipes, contracts, traps and the mandatory documentation-update rule.
whenToUse: Use when adding an entity/UseCase/controller/migration, adding or changing a permission or rate policy, reviewing backend compliance, fixing an API bug, or changing the backend side of a shared contract.
---

# SKILL — بک‌اند Clinic

**قبل از کد کامل بخوان.** مرجع تفصیلی: [`ARCHITECTURE.md`](./ARCHITECTURE.md)،
[`CODING-RULES.md`](./CODING-RULES.md)، [`API-CONTRACT.md`](./API-CONTRACT.md).
برای فیچر آماده: [`TEMPLATES.md`](./TEMPLATES.md).

## ۰) حالت کار

| حالت | کار |
| --- | --- |
| Continue | کار ناتمام را از مستند/تست پیدا کن، طبق دستور پخت §۳ |
| Extend | Core → Application → Infrastructure → API؛ سپس فرانت |
| Audit | چک‌لیست §۷؛ نقض را با `file:line` گزارش بده |
| Fix | بازتولید → رفع در لایهٔ درست → تست → مستند |

## ۱) نقشهٔ واقعی پروژه

```
backend/
├── Clinic.sln              (فرمت کلاسیک .sln)
├── Directory.Build.props     (NuGetAudit=false، Deterministic؛ هدف: صفر هشدار)
├── NuGet.config  .editorconfig  .env.example
├── 1.Core/Clinic.Core/
│   ├── Common/{BaseEntity, AuditActions, AuthClaims, ICurrentUser}.cs
│   ├── Common/Constants/Roles.cs
│   ├── Common/Security/PermissionKeys.cs
│   ├── Common/Entities/AuditLog.cs
│   ├── Exceptions/DomainExceptions.cs
│   ├── Interfaces/{Repositories,Services}
│   └── Features/{Auth,Files,Dictionary}/...
├── 2.Application/Clinic.Application/
│   ├── Common/{DTOs,Pagination}
│   ├── Features/{Auth,Files,Dictionary}/{DTOs,UseCases,Validators,Mapper,Registration}
│   └── DependencyInjection/ApplicationServiceRegistration.cs
├── 3.Infrastructure/Clinic.Infrastructure/
│   ├── Persistence/{AppDbContext,Configurations,AppDbContextFactory,DbInitializer,Migrations}
│   ├── Common/{Repositories,Services}
│   ├── Features/Auth/{Options,Services}
│   └── DependencyInjection/InfrastructureServiceRegistration.cs
├── 4.EndPoints/Clinic.API/
│   ├── Program.cs
│   ├── Controllers/{AuthController,ItemsController}.cs
│   ├── Middleware/{CorrelationId,SecurityHeaders,GlobalException}
│   ├── Authorization/PermissionAuthorization.cs
│   ├── Common/{ControllerExtensions,HttpUserContext,EnvFile,ProductionConfigurationValidator}
│   └── appsettings*.json
└── Tests/Clinic.Tests/     (42 تست)
```

## ۲) قواعد غیرقابل‌نقض

1. Core بدون EF/ASP.NET؛ Application فقط Core.
2. Controller نازک: Claim → UseCase → `this.OkResponse(...)`؛ بدون `try/catch`.
3. مخزن هرگز `SaveChanges`؛ فقط `IUnitOfWork`.
4. هر UseCase = یک عملیات = یک `SaveChanges`؛ چند ذخیره → تراکنش.
5. موجودیت هرگز از API بیرون نمی‌رود؛ DTO + Mapper.
6. اعتبارسنجی: شکل → FluentValidation؛ وضعیت/مالکیت → UseCase/دامنه.
7. مجوز Policy + مالکیت در UseCase (Get/Update/Delete).
8. `CancellationToken` تا انتهای زنجیره.
9. تاریخ: `DateTime.UtcNow` در DB، ISO-8601 UTC در JSON؛ شمسی‌سازی در فرانت.
10. راز در `.env`؛ `Jwt:Key` ≥۳۲؛ Seed/Swagger فقط Development.
11. کد و پیام‌ها UTF-8؛ پیام کاربر فارسی، شناسه/لاگ انگلیسی.
12. هر تغییر در مستندات ثبت شود (§۸).

## ۳) دستور پخت — فیچر کامل (نمونه: `Note`)

1. **Core**
   - `Features/Notes/Entities/Note.cs` با `Create/Update/IsOwnedBy` و
     `AppValidationException`/`DomainException`.
   - `Features/Notes/Interfaces/Repositories/INoteRepository.cs`:
     `GetByIdAsync`, `ListAsync(NoteQuery)`, `Add`, `SoftDelete` (بدون Save).
   - کلید مجوز در `Common/Security/PermissionKeys.cs` + `RolePermissions`.
2. **Application**
   - `DTOs` (Request/Dto/Mapper)، `Validators` (پیام فارسی)، `UseCases`
     (Create/Update/Delete/Get/List) + ثبت در `NotesServiceRegistration`.
   - List: `PagedRequest`/`PagedResult`؛ فیلتر مالکیت مثل `ListItemsUseCase`.
   - حسابرسی بعد از `SaveChanges` با `IAuditLogService` (best-effort).
3. **Infrastructure**
   - `NoteRepository`؛ `DbSet` + `NoteConfiguration` (طول، ایندکس، فیلتر
     `!IsDeleted`، در صورت نیاز `RowVersion`).
   - ثبت در `InfrastructureServiceRegistration`.
   - `dotnet ef migrations add AddNotes --project 3.Infrastructure/Clinic.Infrastructure --startup-project 4.EndPoints/Clinic.API`
4. **API**
   - کنترلر نازک با `[Authorize(Policy = PermissionKeys.PolicyPrefix + ...)]`.
   - نوشتن‌ها `[EnableRateLimiting("write-strict")]`.
   - خواندن userId از `ICurrentUser` (تزریق‌شده)، نه `HttpContext`.
5. **تست + مستند**
   - `NoteTests` (دامنه)، `NoteRepositoryTests` (InMemory).
   - `API-CONTRACT.md`، `PERSISTENCE.md` در صورت الگوی تازه.

## ۴) دستور پخت — Endpoint و مجوز

- مجوز جدید: `PermissionKeys` → `RolePermissions` → Policy خودکار → آینهٔ فرانت
  → `npm run check:permissions`.
- Policy فقط `Perm:<key>`.
- برای خواندن تک‌رکورد: `GetById` + بررسی `IsOwnedBy`/`files.manage`.
- برای فهرست: فیلتر مالکیت **در کوئری**، نه بعد از خواندن همه.
- نرخ: مسیر پرهزینه → `[EnableRateLimiting("auth-strict"|"write-strict")]`.
- DTO ورودی nullable؛ نبود فیلد → ۴۰۰، نه `NullReference`.

## ۵) قراردادهای ثابت

| موضوع | مقدار |
| --- | --- |
| ورود | `POST /api/auth/login` با `{email,password}` → `AuthResponse` |
| تمدید | `POST /api/auth/refresh` با `{refreshToken}`؛ چرخش + تشخیص استفادهٔ مجدد |
| خروج | `POST /api/auth/logout` (Bearer) + `allDevices` اختیاری |
| کاربر جاری | `GET /api/auth/me` |
| فایل | `POST /api/files`, `GET/DELETE /api/files/{id}` (GET باینری) |
| صفحه‌بندی | `page` از ۱، `pageSize` ۲۰ (سقف ۱۰۰)، `sortBy` allow-list |
| خطا | `success/message/errors/correlationId`؛ ۴۰۰/۴۰۱/۴۰۳/۴۰۴/۴۰۹/۴۲۹/۵۰۰/۵۰۳ |
| سلامت | `/health/live`, `/health` (۵۰۳ اگر DB قطع) |
| نرخ | Global 100/min، `auth-strict` ۵، `write-strict` ۳۰، `upload-strict` ۱۰ |

## ۶) تله‌ها

- **پورت ۷۰۰۰** ممکن است اشغال باشد؛ تست با `ASPNETCORE_URLS=http://127.0.0.1:7100`.
- **`dotnet ef`** با `EF.IsDesignTime` گارد شده؛ خطای JWT design-time طبیعی نیست.
- **`RowVersion`** در InMemory تست نمی‌شود؛ برای هم‌زمانی واقعی SQL لازم است.
- **Soft delete**: `GetByIdAsync` ردیف حذف‌شده را نمی‌بیند؛ برای بازیابی
  `IgnoreQueryFilters` فقط در گزارش.
- **Enum وضعیت** روی سیم رشتهٔ lowercase (`draft/published/archived`)؛ عدد
  نفرست.
- **`PagedRequest`** مقادیر خارج از بازه را اصلاح می‌کند، نه ۴۰۰.
- **حسابرسی best-effort** است؛ اگر سیاست سازمانی اجباری است، با تراکنش ببند.
- **مولد پروژه** `outputTemplate`/`MessageTemplate` را حفظ می‌کند؛ جایگزینی
  کور نکن.
- **PowerShell 5.1**: `.ps1` بدون BOM → فارسی خراب؛ BOM لازم است.
- **API process** فایل‌های `bin` را قفل می‌کند؛ قبل از build نمونهٔ در حال اجرا
  را ببند.

## ۷) چک‌لیست پیش از تحویل

- [ ] `dotnet build Clinic.sln` بدون خطا/هشدار
- [ ] `dotnet test Clinic.sln` سبز (۴۲+)
- [ ] Swagger مسیر جدید را نشان می‌دهد (Development)
- [ ] بدون توکن ۴۰۱، غیرمجاز ۴۰۳، ناموجود ۴۰۴، بدنهٔ بد ۴۰۰، تضاد ۴۰۹
- [ ] مجوز + مالکیت هر دو
- [ ] `CancellationToken` کامل
- [ ] مهاجرت ساخته/بازبینی شده؛ DB تولید با پشتیبان
- [ ] حسابرسی عملیات حساس
- [ ] مستند (§۸)
- [ ] اسکن Mojibake خالی

## ۸) ثبت در مستندات

| تغییر | سند |
| --- | --- |
| Endpoint/DTO/وضعیت | [`API-CONTRACT.md`](./API-CONTRACT.md) |
| موجودیت/مهاجرت/ایندکس | [`PERSISTENCE.md`](./PERSISTENCE.md) |
| قاعدهٔ دامنه/کد | [`CODING-RULES.md`](./CODING-RULES.md) + [`TEMPLATES.md`](./TEMPLATES.md) |
| مجوز/نرخ/امنیت | [`SECURITY.md`](./SECURITY.md) / [`RATE-LIMITING.md`](./RATE-LIMITING.md) + `docs/SECURITY.md` |
| تصمیم معماری | ADR در [`../docs/DECISIONS.md`](../../docs/DECISIONS.md) |
| الگوی تازه | همین فایل + `TEMPLATES.md` |

قاعدهٔ کامل: [`../docs/DOCUMENTATION.md`](../../docs/DOCUMENTATION.md).
