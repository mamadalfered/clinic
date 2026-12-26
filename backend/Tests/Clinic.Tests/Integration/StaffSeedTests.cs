using Clinic.Core.Common.Constants;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Interfaces.Services;
using Clinic.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace Clinic.Tests.Integration;

/// <summary>
/// رگرسیون: جریان «شماره → OTP → پنل» باید برای نقش‌های کلیدی کار کند.
///
/// <para>
/// اگر روزی seed یا نگاشت نقش→مجوز عوض شود و یک حساب موبایل‌دار مجوز
/// <c>care.read</c> از دست بدهد، این تست قرمز می‌شود (وگرنه کاربر با OTP
/// وارد پنل نمی‌شود و به /forbidden می‌افتد).
/// </para>
/// </summary>
public sealed class StaffSeedTests
{
    private static AppDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase("staff-seed-" + Guid.NewGuid())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics
                .InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        return new AppDbContext(options);
    }

    private static DbInitializer NewInitializer(AppDbContext context) =>
        new(context, new FakeHasher(), new DevelopmentEnvironment(),
            NullLogger<DbInitializer>.Instance);

    [Fact]
    public async Task Seed_creates_staff_account_per_role_with_care_read()
    {
        await using var ctx = NewContext();

        await NewInitializer(ctx).SeedAsync("admin@example.com", "Admin@12345", "مدیر");

        foreach (var (mobile, _, role) in DbInitializer.StaffAccounts)
        {
            var user = await ctx.Users
                .Include(u => u.RoleAssignments)
                .FirstOrDefaultAsync(u => u.Mobile == mobile);

            Assert.NotNull(user);
            Assert.True(user!.HasRole(role), $"حساب {mobile} نقش «{role}» ندارد.");
            Assert.Contains(PermissionKeys.CareRead, RolePermissions.ForRoles(user.RoleKeys));
        }
    }

    [Fact]
    public async Task Seed_attaches_admin_mobile_to_existing_email_admin_without_duplicate()
    {
        await using var ctx = NewContext();

        await NewInitializer(ctx).SeedAsync("admin@example.com", "Admin@12345", "مدیر");

        var admins = await ctx.Users
            .Include(u => u.RoleAssignments)
            .Where(u => u.Email == "admin@example.com")
            .ToListAsync();

        Assert.Single(admins);
        Assert.Equal(DbInitializer.StaffAccounts[0].Mobile, admins[0].Mobile);
        Assert.True(admins[0].HasRole(Roles.Admin));
    }

    [Fact]
    public async Task Seed_is_idempotent_no_duplicate_users_on_second_run()
    {
        await using var ctx = NewContext();
        var initializer = NewInitializer(ctx);

        await initializer.SeedAsync("admin@example.com", "Admin@12345", "مدیر");
        var firstCount = await ctx.Users.CountAsync();

        await initializer.SeedAsync("admin@example.com", "Admin@12345", "مدیر");
        var secondCount = await ctx.Users.CountAsync();

        Assert.Equal(firstCount, secondCount);
    }

    [Fact]
    public async Task Fresh_otp_user_without_seed_role_has_no_care_read()
    {
        // رفتار پیش‌فرض: کاربر تازه‌ای که seed نشده (نقش ندارد) نباید
        // care.read بگیرد — همان چیزی که باعث /forbidden می‌شود.
        var user = new User { Mobile = "09990000000", FullName = "کاربر تازه" };

        Assert.DoesNotContain(PermissionKeys.CareRead, RolePermissions.ForRoles(user.RoleKeys));
    }

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hash(string plainPassword) => "hashed:" + plainPassword;
        public bool Verify(string plainPassword, string passwordHash) =>
            passwordHash == "hashed:" + plainPassword;
        public bool NeedsRehash(string passwordHash) => false;
    }

    private sealed class DevelopmentEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Clinic.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
