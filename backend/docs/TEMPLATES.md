# الگوهای آماده (بک‌اند)

> این‌ها اسکلت‌اند؛ نام‌ها را با دامنهٔ خودت عوض کن. برای نمونهٔ کامل و
> واقعی، فیچرهای `Files` و `Dictionary` را ببین.

## ۱) موجودیت

```csharp
namespace Clinic.Core.Features.Notes.Entities;

public sealed class Note : BaseEntity
{
    public const int TitleMaxLength = 200;

    public string Title { get; private set; } = string.Empty;
    public string? Body { get; private set; }
    public Guid OwnerId { get; private set; }

    private Note() { } // EF

    public static Note Create(string? title, string? body, Guid ownerId, DateTime now)
    {
        var normalized = title?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
            throw new AppValidationException("عنوان یادداشت الزامی است.");
        if (normalized.Length > TitleMaxLength)
            throw new AppValidationException($"عنوان حداکثر {TitleMaxLength} کاراکتر است.");
        if (ownerId == Guid.Empty)
            throw new AppValidationException("مالک یادداشت نامعتبر است.");

        return new Note
        {
            Title = normalized,
            Body = string.IsNullOrWhiteSpace(body) ? null : body.Trim(),
            OwnerId = ownerId,
            CreatedAt = now,
        };
    }

    public void Update(string? title, string? body, DateTime now)
    {
        if (IsDeleted) throw new DomainException("یادداشت حذف‌شده قابل ویرایش نیست.");
        var normalized = title?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
            throw new AppValidationException("عنوان یادداشت الزامی است.");

        Title = normalized;
        Body = string.IsNullOrWhiteSpace(body) ? null : body.Trim();
        UpdatedAt = now;
    }

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerId == userId;
}
```

## ۲) Configuration

```csharp
public sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.ToTable("Notes");
        builder.HasKey(note => note.Id);
        builder.Property(note => note.Title).HasMaxLength(Note.TitleMaxLength).IsRequired();
        builder.Property(note => note.Body).HasMaxLength(4000);
        builder.HasIndex(note => new { note.OwnerId, note.CreatedAt });
        builder.HasQueryFilter(note => !note.IsDeleted);
    }
}
```

## ۳) مخزن

```csharp
public sealed class NoteRepository : INoteRepository
{
    private readonly AppDbContext _context;
    public NoteRepository(AppDbContext context) => _context = context;

    public Task<Note?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _context.Notes.FirstOrDefaultAsync(note => note.Id == id, ct);

    public void Add(Note note) => _context.Notes.Add(note);

    /* ⚠️ SaveChanges این‌جا نیست؛ UnitOfWork در UseCase ذخیره می‌کند. */
}
```

## ۴) UseCase

```csharp
public sealed class CreateNoteUseCase
{
    private readonly INoteRepository _notes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _audit;

    public CreateNoteUseCase(INoteRepository notes, IUnitOfWork unitOfWork, IAuditLogService audit)
        => (_notes, _unitOfWork, _audit) = (notes, unitOfWork, audit);

    public async Task<NoteDto> ExecuteAsync(CreateNoteRequest request, Guid userId,
        string? ip, string? userAgent, CancellationToken ct = default)
    {
        var note = Note.Create(request.Title, request.Body, userId, DateTime.UtcNow);

        _notes.Add(note);
        await _unitOfWork.SaveChangesAsync(ct);

        await _audit.LogAsync(userId, "note-created", nameof(Note), note.Id.ToString(),
            $"ایجاد یادداشت «{note.Title}».", ip, userAgent, ct);

        return NoteMapper.ToDto(note);
    }
}
```

## ۵) Validator

```csharp
public sealed class CreateNoteRequestValidator : AbstractValidator<CreateNoteRequest>
{
    public CreateNoteRequestValidator()
    {
        RuleFor(request => request.Title)
            .NotEmpty().WithMessage("عنوان یادداشت الزامی است.")
            .MaximumLength(Note.TitleMaxLength)
            .WithMessage($"عنوان حداکثر {Note.TitleMaxLength} کاراکتر است.");
    }
}
```

## ۶) کنترلر

```csharp
[ApiController]
[Route("api/notes")]
[Produces("application/json")]
[Authorize]
public sealed class NotesController : ControllerBase
{
    private readonly CreateNoteUseCase _create;
    private readonly ICurrentUser _currentUser;

    public NotesController(CreateNoteUseCase create, ICurrentUser currentUser)
        => (_create, _currentUser) = (create, currentUser);

    [HttpPost]
    [Authorize(Policy = PermissionKeys.PolicyPrefix + PermissionKeys.NotesCreate)]
    [EnableRateLimiting("write-strict")]
    public async Task<IActionResult> Create([FromBody] CreateNoteRequest request,
        CancellationToken cancellationToken)
    {
        var note = await _create.ExecuteAsync(request, this.RequireUserId(), this.ClientIp(),
            this.UserAgent(), cancellationToken);
        return this.CreatedResponse(note, "یادداشت ایجاد شد.");
    }
}
```

## ۷) ثبت DI

```csharp
public static class NotesServiceRegistration
{
    public static IServiceCollection AddNotes(this IServiceCollection services)
    {
        services.AddScoped<CreateNoteUseCase>();
        services.AddScoped<INoteRepository, NoteRepository>();
        services.AddValidatorsFromAssemblyContaining<CreateNoteRequestValidator>();
        return services;
    }
}
```

## ۸) تست دامنه

```csharp
[Fact]
public void Create_WithEmptyTitle_ThrowsValidation()
{
    Assert.Throws<AppValidationException>(() =>
        Note.Create("  ", null, Guid.NewGuid(), DateTime.UtcNow));
}
```

## ۹) افزودن مجوز

1. `PermissionKeys`: `public const string NotesRead = "notes.read";` ...
2. `All` و `RolePermissions`.
3. Policy خودکار ساخته می‌شود (`AddPermissionPolicies`).
4. فرانت: `PERMISSIONS.NOTES_READ` در `permissions.js`.
5. `npm run check:permissions`.

## چک‌لیست شکستن فیچر تجمیعی (`*Feature.cs`)

روش تأییدشده در ۱۳ فیچر (Livestock، Ads، Billing، Chat، Site، Expo، Cms، Admin، Checklists، Providers، …):

1. محتوای فایل را نگاشت کن: `DTOs` / `Mapper` / `UseCase`ها به‌تفکیک.
2. `DTOs/<Name>Dtos.cs` بساز (همهٔ DTO و Requestها؛ `PagedRequest` در query).
3. `<Name>Mapper.cs` بساز — نگاشت‌ها را از داخل UseCase/کلاس‌ها بیرون بکش.
4. برای هر UseCase یک فایل در `UseCases/` با namespace `...<Name>.UseCases`؛
   منطق، پیام‌های خطا و کامنت‌های هشدار را **بدون تغییر** منتقل کن.
5. `<Name>ServiceRegistration.cs`: `using ...<Name>.UseCases;` اضافه کن.
6. کنترلرها: `using ...<Name>.DTOs;` و `...<Name>.UseCases;` (نه ریشهٔ فیچر).
7. `Get-Process Clinic.API | Stop-Process -Force` → `dotnet build` → `dotnet test`.
8. `node scripts/check-backend-structure.mjs --update` تا بدهی از baseline کم شود.
9. تأیید زندهٔ یک Endpoint از همان فیچر با توکن ادمین؛ سپس مستند §۷ معماری به‌روز شود.

⚠️ دام‌های واقعی: `ICurrentUser` در `Clinic.Core.Common` است، `RequirePermission`
در `Clinic.Application.Common.Authorization`، `AuditLog` در
`Clinic.Core.Common.Entities`؛ نبودشان خطای CS0246/CS1061 می‌دهد.