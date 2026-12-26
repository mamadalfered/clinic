# شروع کار در بک‌اند

## روز اول

1. `backend/README` و [ARCHITECTURE.md](./ARCHITECTURE.md) را بخوان.
2. `backend/.env` بساز و بک‌اند را اجرا کن (`dotnet run --project 4.EndPoints/Clinic.API`).
3. Swagger (`/swagger`) را باز کن و با حساب ادمین وارد شو؛ یک فایل آپلود کن و دیکشنری را بخوان.
4. `dotnet test` را اجرا کن؛ ۴۲ تست باید سبز شوند.
5. `FilesController` → `UploadFileUseCase` → `MediaFileRepository` → `IFileStorage` را دنبال کن؛
   این مسیر کامل، الگوی بقیه است.

## نقشهٔ ذهنی

| سؤال | پاسخ |
| --- | --- |
| قاعدهٔ کسب‌وکار کجا؟ | متد موجودیت در `1.Core` |
| بررسی مالکیت کجا؟ | UseCase در `2.Application` |
| اعتبارسنجی ورودی کجا؟ | Validator همان فیچر |
| مجوز «چه کاری» کجا؟ | Policy روی کنترلر |
| ذخیره کجا؟ | `IUnitOfWork.SaveChangesAsync` در UseCase |
| پاسخ HTTP کجا؟ | `ControllerExtensions` |
| خطا کجا مدیریت می‌شود؟ | `GlobalExceptionMiddleware` |

## افزودن یک فیچر کامل — «یادداشت»

### ۱) دامنه

`1.Core/Features/Notes/Entities/Note.cs`:

- ارث از `BaseEntity`.
- `Title`, `Body`, `OwnerId`.
- متد `Create` با اعتبارسنجی (عنوان خالی → `AppValidationException`)،
  `Update`, `IsOwnedBy`.

`1.Core/Features/Notes/Interfaces/Repositories/INoteRepository.cs`:

```csharp
Task<Note?> GetByIdAsync(Guid id, CancellationToken ct = default);
Task<(IReadOnlyList<Note> Items, int TotalCount)> ListAsync(NoteQuery query, CancellationToken ct = default);
void Add(Note note);
```

### ۲) زیرساخت

- `DbSet<Note>` در `AppDbContext`.
- `NoteConfiguration`: طول‌ها، ایندکس `(OwnerId, CreatedAt)`، فیلتر حذف نرم.
- `NoteRepository` (بدون SaveChanges).
- ثبت در `InfrastructureServiceRegistration`.
- مهاجرت: `dotnet ef migrations add AddNotes ...`.

### ۳) کاربرد

- `NoteDtos` (NoteDto, CreateNoteRequest, UpdateNoteRequest, ListNotesRequest : PagedRequest).
- `NoteValidators` (عنوان ۳..۲۰۰).
- `CreateNoteUseCase`, `UpdateNoteUseCase`, `DeleteNoteUseCase`, `GetNoteUseCase`,
  `ListNotesUseCase` (مالکیت مثل `MediaFile`).
- `NoteMapper`.
- `NotesServiceRegistration` + فراخوانی در `AddApplication`.

### ۴) مجوز و API

- کلیدهای `notes.read/create/update/delete/manage-all` به `PermissionKeys`
  و `RolePermissions` اضافه کن.
- `NotesController` نازک با `[Authorize(Policy = PermissionKeys.PolicyPrefix + ...)]`.
- نوشتن‌ها `[EnableRateLimiting("write-strict")]`.
- به‌روزرسانی `API-CONTRACT.md`، `front/src/core/access/permissions.js` و
  `npm run check:permissions`.

### ۵) تست

- `NoteTests` (قواعد دامنه).
- `NoteRepositoryTests` (فیلتر مالک/حذف نرم/صفحه‌بندی) با InMemory.
- در صورت امکان، تست UseCase با fake.

### ۶) فرانت

- `front/src/features/notes` با services/hooks/schemas/pages.
- مسیر `/notes` + آیتم منو + `<Can>`.
- `npm run check` و `npm run smoke`.

## دیباگ سریع

| مشکل | بررسی |
| --- | --- |
| ۴۰۱ روی Endpoint محافظت‌شده | هدر `Authorization`، انقضای توکن، `Jwt:Key` |
| ۴۰۳ با وجود مجوز | Claim `perm` در توکن (از `/auth/me` ببین) و نام Policy |
| ۴۰۴ عجیب | Route constraint، مسیر، `IsDeleted` (فیلتر سراسری) |
| ۴۰۹ | `RowVersion`؛ رکورد را دوباره بخوان |
| ۵۰۰ | لاگ Serilog با `CorrelationId`؛ در توسعه `details` پاسخ |
| ۴۲۹ | سیاست نرخ؛ `Retry-After` |

## قواعد غیرقابل‌مذاکره

- کنترلر بدون منطق.
- مخزن بدون `SaveChanges`.
- `CancellationToken` تا انتها.
- مجوز + مالکیت، هر دو.
- مهاجرت بدون بازبینی SQL و بدون پشتیبان ممنوع.
