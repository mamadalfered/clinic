using Clinic.Core.Common.Constants;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Interfaces.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Clinic.Infrastructure.Persistence;

/// <summary>
/// مهاجرت و دادهٔ اولیه.
///
/// <para>
/// ⚠️ Seed در محیط توسعه همیشه اجرا می‌شود و در محیط‌های دیگر فقط با اجازهٔ
/// صریح <c>Database:AllowSeedOutsideDevelopment</c>.
/// </para>
///
/// <para>
/// ⚠️ Idempotent است: اجرای دوباره رکورد تکراری نمی‌سازد (بر اساس ایمیل/نام).
/// </para>
/// </summary>
public sealed class DbInitializer
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DbInitializer> _logger;

    public DbInitializer(AppDbContext context, IPasswordHasher passwordHasher,
        IHostEnvironment environment, ILogger<DbInitializer> logger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _environment = environment;
        _logger = logger;
    }

    /// <summary>
    /// حساب‌های کارکنان برای ورود با موبایل (جریان «شماره → OTP → پنل»).
    /// هر ردیف = (موبایل، نام نمایشی، کلید نقش). همه نقش‌ها بستهٔ کارکنان
    /// (<c>care.read</c>/<c>care.write</c>) را می‌گیرند تا مستقیم به پنل برسند.
    /// </summary>
    public static readonly (string Mobile, string FullName, string Role)[] StaffAccounts =
    {
        ("09120000001", "مدیر کلینیک", Roles.Admin),
        ("09120000002", "منشی پذیرش", Roles.Receptionist),
        ("09120000003", "پزشک نمونه", Roles.Doctor),
        ("09120000004", "پرستار نمونه", Roles.Nurse),
        ("09120000005", "صندوق‌دار", Roles.Cashier),
        ("09120000006", "حسابدار", Roles.Accountant),
    };

    /// <summary>اجرای همهٔ مهاجرت‌های ثبت‌شده.</summary>
    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("اجرای مهاجرت‌های دیتابیس...");
        await _context.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>ساخت حساب مدیر و دادهٔ نمونهٔ کلینیک (اگر وجود نداشته باشد).</summary>
    public async Task SeedAsync(string adminEmail, string adminPassword, string adminFullName,
        CancellationToken cancellationToken = default)
    {
        if (!_environment.IsDevelopment()
            && !Environment.GetEnvironmentVariable("Database__AllowSeedOutsideDevelopment")
                .Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Seed بیرون از محیط توسعه اجرا نشد.");
            return;
        }

        var now = DateTime.UtcNow;

        var admin = await _context.Users
            .Include(user => user.RoleAssignments)
            .FirstOrDefaultAsync(user => user.Email == adminEmail, cancellationToken);

        if (admin is null)
        {
            admin = new User
            {
                FullName = adminFullName,
                Email = adminEmail,
                PasswordHash = _passwordHasher.Hash(adminPassword),
                IsActive = true,
                CreatedAt = now,
            };

            admin.RoleAssignments.Add(new UserRole
            {
                UserId = admin.Id,
                Role = Roles.Admin,
                Status = UserRoleStatuses.Active,
                RequestedAt = now,
                ReviewedAt = now,
            });

            await _context.Users.AddAsync(admin, cancellationToken);
            _logger.LogInformation("حساب مدیر «{Email}» ساخته شد.", adminEmail);
        }

        // ورود با موبایل برای نقش‌های کلیدی (جریان «شماره → OTP → پنل»).
        // مدیر همان حساب ایمیلی است؛ فقط موبایل/نقش به آن وصل می‌شود تا
        // حساب تکراری با همان شماره ساخته نشود (وگرنه ایندکس یکتای Mobile می‌شکند).
        if (string.IsNullOrEmpty(admin.Mobile))
        {
            admin.Mobile = StaffAccounts[0].Mobile;
            admin.ProfileCompletedAt ??= now;
        }

        if (!admin.HasRole(StaffAccounts[0].Role))
        {
            admin.RoleAssignments.Add(new UserRole
            {
                UserId = admin.Id,
                Role = StaffAccounts[0].Role,
                Status = UserRoleStatuses.Active,
                RequestedAt = now,
                ReviewedAt = now,
            });
        }

        foreach (var (mobile, fullName, role) in StaffAccounts.Skip(1))
        {
            var staff = await _context.Users
                .Include(user => user.RoleAssignments)
                .FirstOrDefaultAsync(user => user.Mobile == mobile, cancellationToken);

            if (staff is null)
            {
                staff = new User
                {
                    FullName = fullName,
                    Mobile = mobile,
                    Email = string.Empty,
                    PasswordHash = string.Empty,
                    IsActive = true,
                    ProfileCompletedAt = now,
                    CreatedAt = now,
                };

                await _context.Users.AddAsync(staff, cancellationToken);
            }

            if (!staff.HasRole(role))
            {
                staff.RoleAssignments.Add(new UserRole
                {
                    UserId = staff.Id,
                    Role = role,
                    Status = UserRoleStatuses.Active,
                    RequestedAt = now,
                    ReviewedAt = now,
                });
            }
        }

        if (!await _context.Specialties.AnyAsync(cancellationToken))
        {
            var seedSpecialties = new (string Key, string Title, string Icon, int Order)[]
            {
                ("general", "پزشکی عمومی", "stethoscope", 1),
                ("dentistry", "دندانپزشکی", "dentistry", 2),
                ("gynecology", "زنان و زایمان", "pregnant_woman", 3),
                ("ultrasound", "سونوگرافی", "monitor_heart", 4),
            };

            foreach (var (key, title, icon, order) in seedSpecialties)
                await _context.Specialties.AddAsync(
                    Specialty.Create(key, title, icon, order, now), cancellationToken);

            _logger.LogInformation("کاتالوگ تخصص‌ها seed شد.");
        }

        if (!await _context.Doctors.AnyAsync(cancellationToken))
        {
            await _context.Doctors.AddAsync(
                Doctor.Create("دکتر سارا محمدی", "dentistry", "09121234567", null, 900_000,
                    null, now), cancellationToken);

            await _context.Doctors.AddAsync(
                Doctor.Create("دکتر مریم نوری", "gynecology", "09121234568", null, 1_200_000,
                    null, now), cancellationToken);
        }

        // لینک حساب کاربریِ نقش پزشک به یک رکورد پزشک (برای پنل پزشک در محیط demo).
        // idempotent: فقط وقتی لینکی وجود ندارد و یک پزشک بدون لینک هست.
        var doctorStaffMobile = StaffAccounts.FirstOrDefault(s => s.Role == Roles.Doctor).Mobile;
        if (!string.IsNullOrEmpty(doctorStaffMobile))
        {
            var doctorUser = await _context.Users
                .FirstOrDefaultAsync(user => user.Mobile == doctorStaffMobile, cancellationToken);
            if (doctorUser is not null
                && !await _context.Doctors.AnyAsync(d => d.UserId == doctorUser.Id, cancellationToken))
            {
                var freeDoctor = await _context.Doctors
                    .FirstOrDefaultAsync(d => d.UserId == null, cancellationToken);
                freeDoctor?.LinkUser(doctorUser.Id, now);
            }
        }

        if (!await _context.ClinicServices.AnyAsync(cancellationToken))
        {
            await _context.ClinicServices.AddAsync(
                ClinicService.Create("جرم‌گیری", "dentistry", 30, 900_000, 200_000, now),
                cancellationToken);

            await _context.ClinicServices.AddAsync(
                ClinicService.Create("ویزیت بارداری", "gynecology", 20, 1_200_000, 300_000, now),
                cancellationToken);
        }

        if (!await _context.DrugInteractionRules.AnyAsync(cancellationToken))
        {
            var seedInteractions = new (string A, string B, string Severity, string Desc)[]
            {
                ("warfarin", "aspirin", InteractionSeverities.Severe, "افزایش خطر خونریزی"),
                ("warfarin", "ایبوپروفن", InteractionSeverities.Severe, "افزایش خطر خونریزی گوارشی"),
                ("simvastatin", "clarithromycin", InteractionSeverities.Severe, "افزایش خطر رابدومیولیز"),
                ("lisinopril", "spironolactone", InteractionSeverities.Moderate, "خطر هایپرکالمی"),
                ("metformin", "contrast", InteractionSeverities.Moderate, "قطع قبل از ماده حاجب"),
            };
            foreach (var (a, b, severity, desc) in seedInteractions)
                await _context.DrugInteractionRules.AddAsync(
                    DrugInteractionRule.Create(a, b, severity, desc, now), cancellationToken);

            _logger.LogInformation("قوانین تداخل دارویی seed شد.");
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
