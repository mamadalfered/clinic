# آزمون بک‌اند

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

## ۱) ساختار

```
Tests/Clinic.Tests/
├── Common/                    ← صفحه‌بندی، کاتالوگ مجوز، قواعد دامنه
├── Domain/                    ← رفتار موجودیت‌ها (پروفایل، فایل، …)
├── Persistence/               ← مخزن‌های EF InMemory
└── Integration/               ← تست یکپارچهٔ API
    ├── ApiTestFactory.cs      ← هاست تست + config محیطی + کلاینت/IP
    ├── TestTokens.cs          ← توکن واقعی HS256 برای هر نقش
    ├── HarnessSmokeTests.cs   ← ۴۰۱/۴۰۳/۴۰۰ و شکل ApiResponse
    ├── ForwardedHeadersRateLimitTests.cs
    ├── ApiEndpointCatalog.cs  ← کشف Endpointها با Reflection
    ├── RoleEndpointMatrixTests.cs
    ├── OwnershipIdorTests.cs
    ├── SqlServerApiFactory.cs ← LocalDB + شمارندهٔ SELECT
    └── QueryBudgetTests.cs
```

- xUnit 2.9.2 + Microsoft.NET.Test.Sdk + EF InMemory +
  `Microsoft.AspNetCore.Mvc.Testing`.
- `GlobalUsings.cs`: `global using Xunit;`.
- بدون ترتیب وابسته؛ هر تست مستقل.

## ۲) اجرا

```powershell
dotnet test Clinic.sln
dotnet test Clinic.sln --filter "FullyQualifiedName~RoleEndpointMatrixTests"
dotnet test Clinic.sln --filter "FullyQualifiedName~OwnershipIdorTests"
dotnet test Clinic.sln --collect:"XPlat Code Coverage"
```

- کل مجموعه: **۲۰۹ تست**.
- تست‌های LocalDB (`QueryBudgetTests`) روی ماشینی بدون SQL Server LocalDB
  **Skip** می‌شوند (نه Fail)؛ در CI می‌توانید LocalDB/Testcontainers بدهید.
- ماتریس نقش×Endpoint به دیتابیس InMemory و بدون شبکه نیاز دارد و چند ثانیه
  طول می‌کشد.

## ۳) هارنس یکپارچگی

### پیکربندی

`Program.cs` بخشی از تنظیمات (JWT، CORS، ForwardedHeaders، سقف نرخ) را **پیش
از** `builder.Build()` می‌خواند؛ بنابراین `ConfigureAppConfiguration` دیرهنگام
است و به آن نمی‌رسد. هارنس همان کلیدها را با **متغیر محیطی فرایند** ست می‌کند
(`ApiTestFactory.TestConfig.EnsureEnvironment`) پیش از ساخت هاست:

| متغیر | مقدار تست |
| --- | --- |
| `Jwt__Key` / `Issuer` / `Audience` | کلید تست ۴۴ کاراکتری، `ClinicAPI`، `ClinicApp` |
| `RateLimiting__AuthEndpoints__PermitLimit` | `3` (برای تست ۴۲۹) |
| `RateLimiting__General/Write/Upload__PermitLimit` | `100000` (تا تست‌های دیگر به ۴۲۹ نخورند) |
| `ForwardedHeaders__KnownNetworks__0` | `172.16.0.0/12` |
| `Storage__RootPath` | پوشهٔ موقت یکتا |
| `Database__MigrateOnStartup` / `SeedOnStartup` | `false` |

`EnvFile` فقط کلیدهای غایب را پر می‌کند و بر متغیر محیطی واقعی اولویت ندارد؛
پس این مقادیر در کل اجرای تست پایدار می‌مانند.

### توکن و نقش

`TestTokens.Create(role)` یک JWT واقعی HS256 با همان Issuer/Audience/کلید
می‌سازد و Claimهای `sub`، `role`، `perm` (از `RolePermissions.ForRole`) را
می‌گذارد. به این ترتیب هیچ مسیر میان‌بُری برای احراز هویت وجود ندارد و
`MapInboundClaims=false`، Policyها و `OnChallenge`/`OnForbidden` واقعی آزموده
می‌شوند.

### IP کلاینت

`TestServer` مقدار `RemoteIpAddress` ندارد؛ یک `IStartupFilter` پیش از
`UseForwardedHeaders` هدر `X-Test-Remote-IP` را روی
`HttpContext.Connection.RemoteIpAddress` می‌گذارد. `ForwardedHeadersRateLimitTests`
ثابت می‌کند زنجیرهٔ `X-Forwarded-For` فقط از پروکسی مورد اعتماد خوانده می‌شود،
`ForwardLimit=1` رعایت می‌شود، ۴۲۹ با `Retry-After` و `ApiResponse` برمی‌گردد
و پارتیشن IPهای مختلف از هم جداست.

### ماتریس نقش×Endpoint

`ApiEndpointCatalog` همهٔ کنترلرهای عمومی را با Reflection می‌خواند و برای هر
Action این‌ها را استخراج می‌کند: Method، مسیر، `[AllowAnonymous]`، Policyهای
`[Authorize]` و مالکیت. `RoleEndpointMatrixTests` برای هر سلول:

- عمومی: نباید ۴۰۱/۴۰۳/۵xx بدهد.
- نقش بدون مجوز: دقیقاً ۴۰۳.
- نقش دارای مجوز: ۴۰۱ یا ۵xx ممنوع است؛ ۴۰۳ فقط اگر قاعدهٔ کسب‌وکار باشد
  مجاز است (Policy و انتظار هر دو از `RolePermissions` می‌آیند، پس خطای
  Policy ممکن نیست).

گارد پوشش `Every_endpoint_has_a_valid_explicit_access_rule` تضمین می‌کند
Endpoint بدون قاعدهٔ صریح، کلید مجوز ناشناخته یا مجوز بدون نقش باقی نماند.

### مالکیت (IDOR)

`OwnershipIdorTests` سه ماژول پرخطر را می‌سنجد: ویرایش فارم توسط غریبه، افزودن
عضو به فارم غریبه، ویرایش محصول شرکت دیگر و خواندن/حذف فایل خصوصی دیگران.
این تست یک آسیب واقعی را هم پیدا کرد: نقش `farm` مجوز `farms.manage` داشت و
`FarmAccess` آن را «دسترسی به همهٔ فارم‌ها» تفسیر می‌کرد. این کلید از بستهٔ
نقش دامدار حذف شد؛ مالکیت/عضویت با `farms.write` + `OwnerId` بررسی می‌شود.

### بودجهٔ کوئری

`QueryBudgetTests` روی SQL Server LocalDB اجرا می‌شود و با
`DbCommandInterceptor` تعداد SELECTهای `GET /api/admin/dashboard` را می‌شمارد.
سقف فعلی **۴** است (مسیر تجمیعی واقعی: ۲) تا رگرسیون N+1 سریع شکست بخورد.
SQLite استفاده نمی‌شود چون `SUM` روی `decimal` را پشتیبانی نمی‌کند؛ LocalDB
همان SQL بهره‌برداری را اجرا می‌کند.

## ۴) الگوها

- **Arrange/Act/Assert** با فاصلهٔ خط.
- `[Theory]` برای حالت‌های مرزی (`null`, `""`, `"   "`).
- نام: `Create_WithEmptyTitle_ThrowsValidation`.
- تست باید رفتار عمومی را بسنجد، نه private.
- برای استثنا: `Assert.Throws<T>` + بررسی پیام معنادار (نه متن کامل شکننده).

## ۵) InMemory — محدودیت‌ها

- `rowversion`/concurrency واقعی را شبیه‌سازی نمی‌کند.
- `LIKE` و collation SQL Server تفاوت دارد.
- تراکنش واقعی ندارد.
- `SUM` روی `decimal` و رفتار SQL واقعی را نمی‌سنجد؛ برای آن LocalDB یا
  Testcontainers لازم است.

## ۶) تست UseCase

UseCaseها به قراردادهای Core وابسته‌اند؛ با fake ساده تست می‌شوند:

```csharp
sealed class FakeItemRepository : IItemRepository { /* ... */ }
sealed class FakeUnitOfWork : IUnitOfWork { public int Saves { get; private set; } }
sealed class FakeCurrentUser : ICurrentUser { /* ... */ }
```

موارد ارزشمند: «کاربر غیرمالک → Forbidden»، «رکورد ناموجود → NotFound»،
«SaveChanges یک‌بار»، «حسابرسی ثبت شد».

## ۷) تست یکپارچگی API

پیاده‌سازی واقعی در پوشهٔ `Integration/` است. برای Endpoint تازه:

1. Policy و `[AllowAnonymous]` را در کنترلر صریح بگذار؛ ماتریس خودکار آن را
   برمی‌دارد.
2. اگر قاعدهٔ کسب‌وکار ۴۰۳ می‌دهد، دلیلش را در UseCase/کنترلر کامنت کن؛
   ماتریس ۴۰۳ِ نقشِ مجاز را فقط به‌عنوان قاعدهٔ کسب‌وکار می‌پذیرد.
3. برای دادهٔ مالکیت‌دار، تست IDOR با دو کاربر (مالک/غریبه) اضافه کن.
4. اگر پاسخ شکل `ApiResponse` دارد، `success`/`correlationId` را هم بسنج.

> `public partial class Program;` در انتهای `Program.cs` برای همین کار است.

## ۸) پوشش

- هدف عددی تعیین نکن؛ هدف «هر قاعدهٔ کسب‌وکار یک تست» است.
- افت پوشش در PR باید دلیل داشته باشد.
- تست‌های شکننده (زمان/شبکه) را با تزریق زمان/انتزاع سرویس ایزوله کن.