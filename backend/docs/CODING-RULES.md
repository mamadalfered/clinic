# قواعد کدنویسی بک‌اند

## ۱) نام‌گذاری

| مورد | قاعده | نمونه |
| --- | --- | --- |
| کلاس/رکord | PascalCase، مفرد | `UploadFileUseCase` |
| اینترفیس | `I` + PascalCase | `IMediaFileRepository` |
| متد async | پسوند `Async` | `GetByIdAsync` |
| فیلد خصوصی | `_camelCase` | `_unitOfWork` |
| DTO ورودی | `<Action><Entity>Request` | `UploadFileRequest` |
| DTO خروجی | `<Entity>Dto` | `MediaFileDto` |
| Policy | `Perm:<key>` | `Perm:files.upload` |
| مسیر | جمع، kebab | `/api/audit-logs` |

## ۲) async و CancellationToken

- همهٔ I/O async است؛ `Task.FromResult` برای پنهان‌کردن I/O ممنوع.
- `CancellationToken` آخرین پارامتر و تا انتهای زنجیره منتقل می‌شود
  (Controller → UseCase → Repository → EF).
- `async void` فقط برای Event Handler مجاز است (در API نداریم).
- از `.Result`/`.Wait()` استفاده نکن (deadlock و اشغال thread).

## ۳) اعتبارسنجی — سه لایه

| لایه | ابزار | چه چیزی |
| --- | --- | --- |
| شکل ورودی | FluentValidation | الزامی‌بودن، طول، قالب، بازه |
| قاعدهٔ دامنه | متدهای موجودیت | گذار وضعیت، قیمت منفی، عنوان خالی |
| دسترسی/مالکیت | UseCase | «این ردیف مال این کاربر است؟» |

- Validator در `Application/Features/<X>/Validators`.
- پیام‌ها فارسی و کاربرپسند؛ نام فیلد فنی ننویس.
- اعتبارسنجی فرانت مکمل است، نه جایگزین.
- برای قاعدهٔ وابسته به داده (تکراری‌بودن) در UseCase بررسی کن، نه Validator
  (Validator نباید به DB بزند).

## ۴) مخزن و UnitOfWork

```csharp
// ✅ درست
file.SoftDelete(DateTime.UtcNow);
await _unitOfWork.SaveChangesAsync(cancellationToken);

// ❌ ممنوع
await _files.SaveChangesAsync();     // مخزن ذخیره نمی‌کند
await _files.UpdateAsync(file);      // Update غیرضروری؛ EF تغییرات را می‌فهمد
```

- مخزن فقط `Add`, `GetById`, `List`, `Count`, `Remove` (نرم) دارد.
- کوئری‌های خاص در مخزن همان فیچر باشند، نه یک `GenericRepository` با
  `IQueryable` بیرون‌زده.
- `AsNoTracking` برای خواندنی‌ها؛ برای مسیر ویرایش، ردیابی لازم است.
- `Include` فقط وقتی لازم است؛ برای لیست، Select به DTO یا `AsNoTracking`.

## ۵) DTO و نگاشت

- موجودیت هرگز مستقیم از API بیرون نمی‌رود (نشت فیلد، شکستن قرارداد).
- نگاشت دستی در `Mapper` فیچر؛ AutoMapper در قالب نیست (کم‌وابستگی، خطای
  واضح‌تر).
- DTO ورودی nullable است تا نبود فیلد، خطای ۴۰۰ بدهد نه `NullReference`.
- `decimal` برای پول؛ `double` ممنوع.

## ۶) خطا

- در Core/Application فقط استثناهای دامنه پرتاب کن.
- `try/catch` فقط جایی که «بازیابی» یا «ترجمه» معنا دارد؛ نه دور هر متد.
- `catch (Exception) { }` ممنوع؛ حداقل لاگ با context.
- پیام استثنای دامنه = پیام کاربر؛ جزئیات فنی در `InnerException` و لاگ.
- نوع استثنای جدید = نگاشت در `GlobalExceptionMiddleware` (وگرنه ۵۰۰ می‌شود).

## ۷) لاگ

- از `ILogger<T>` تزریقی استفاده کن؛ `Console.WriteLine` ممنوع.
- لاگ 구조화: `LogInformation("File {FileId} uploaded by {OwnerId}", id, ownerId)`.
- دادهٔ حساس (رمز، توکن، کد ملی) لاگ نمی‌شود.
- لاگ خطای ۵۰۰ با `LogError(exception, ...)`؛ خطای کلاینت با `LogWarning`.

## ۸) کامنت

- کامنت «چرا» بنویس، نه «چه».
- تله‌ها با `⚠️` علامت‌گذاری می‌شوند (الگوی مخزن).
- XML Doc برای API عمومی فیچر و برای تصمیم‌های غیرشهودی.

## ۹) پیکربندی

- `IConfiguration` فقط در `Program.cs` و Registrationها.
- مقدار جادویی در کد نگذار؛ `appsettings` + پیش‌فرض امن در کد.
- تنظیم حساس را در تولید اعتبارسنجی کن (`ProductionConfigurationValidator`).

## ۹٫۱) اندازه و تفکیک کنترلر

- سقف هر فایل کنترلر **۲۲۰ خط** است (`scripts/check-backend-structure.mjs`؛
  بدهی پذیرفته‌شده در `scripts/backend-structure-baseline.json`).
- اگر کنترلر از سقف رد شد، **اول ببین چند دامنهٔ واقعی داخلش است**؛ پیام چک
  («منطق را به UseCase ببر») فقط وقتی درست است که واقعاً منطق در کنترلر باشد.
  کنترلر نازین‌منطق با ۱۶ تزریق و ۱۸ اکشن هم می‌تواند از سقف رد شود.
- شکل صحیح تفکیک: **کنترلر تازه بر پایهٔ زیرمنبع، با همان مسیرها**. کلاس‌های
  جدا می‌توانند `[Route("api/farms")]` یا `[Route("api")]` یکسان داشته باشند؛
  ASP.NET بر اساس الگوی متد مسیریابی می‌کند، پس قرارداد API و تست‌های فرانت
  دست‌نخورده می‌مانند.
- **تله:** تفکیک را با `partial class` در فایل‌های `XController.Members.cs` انجام
  **نده**. آن فایل‌ها الگوی `*Controller.cs` را ندارند و چک اصلاً آن‌ها را نمی‌شمارد
  — یعنی سقف دور زده می‌شود بدون هیچ بهبود واقعی.
- نمونه‌های اعمال‌شده (۲۰۲۶-۱۲-۰۲):
  `FarmsController` → `FarmsController` + `FarmMembersController` +
  `FarmReportsController`؛ `ProductsController` → `ProductsController` +
  `QuotesController` + `ProductDocsController`. مجموع کنترلرها: ۲۴.
- هر XML Doc و کامنت `⚠️` (مثلاً ترتیب عمدی `directory` پیش از `{id:guid}`) باید
  به همان فایل منتقل شود؛ کامنت‌ها بخشی از قاعده‌اند نه تزئینات.

## ۱۰) تست

- برای هر قاعدهٔ دامنه یک تست «باید خطا بدهد».
- نام: `Method_Condition_ExpectedResult`.
- تست نباید به ترتیب اجرا یا DB واقعی وابسته باشد.
