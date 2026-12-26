using Clinic.Core.Features.Auth.Entities;

namespace Clinic.Tests.Domain;

/// <summary>دامنهٔ چرخش SecurityStamp برای ابطال فوری نشست (ADR-032).</summary>
public class SecurityStampDomainTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static User NewUser() => new()
    {
        FullName = "کاربر آزمایش",
        Email = "stamp@example.com",
        Mobile = "09120000009",
    };

    [Fact]
    public void TouchSecurityStamp_ChangesStampAndUpdatedAt()
    {
        var user = NewUser();
        var before = user.SecurityStamp;

        user.TouchSecurityStamp(Now);

        Assert.NotEqual(before, user.SecurityStamp);
        Assert.Equal(Now, user.UpdatedAt);
    }

    [Fact]
    public void TouchSecurityStamp_KeepsActiveFlag()
    {
        var user = NewUser();

        user.TouchSecurityStamp(Now);

        // چرخش stamp نباید وضعیت فعال/غیرفعال را تغییر دهد.
        Assert.True(user.IsActive);
    }

    [Fact]
    public void Deactivate_RotatesStamp()
    {
        var user = NewUser();
        var before = user.SecurityStamp;

        user.Deactivate(Now);

        Assert.False(user.IsActive);
        Assert.NotEqual(before, user.SecurityStamp);
    }
}
