using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Clinic.Infrastructure.Features.Auth.Services;

namespace Clinic.Tests.Security;

/// <summary>تست واحد SecurityStampValidator با کش حافظه و ریپازیتوری ساختگی.</summary>
public class SecurityStampValidatorTests
{
    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly Dictionary<Guid, string> _stamps = new();
        public int GetByIdCalls { get; private set; }

        public void Set(Guid id, string stamp) => _stamps[id] = stamp;

        public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            GetByIdCalls++;
            await Task.Yield();
            return _stamps.TryGetValue(id, out var stamp)
                ? new User { Id = id, FullName = "u", Email = "u@x.co", SecurityStamp = stamp }
                : null;
        }

        public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) => Task.FromResult<User?>(null);
        public Task<User?> GetByMobileAsync(string mobile, CancellationToken ct = default) => Task.FromResult<User?>(null);
        public Task<IReadOnlyList<User>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<User>>(Array.Empty<User>());
        public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) => Task.FromResult(false);
        public Task<int> CountActiveAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task<bool> MobileExistsAsync(string mobile, CancellationToken ct = default) => Task.FromResult(false);
        public Task AddAsync(User user, CancellationToken ct = default) => Task.CompletedTask;
        public Task<(IReadOnlyList<User> Items, int TotalCount)> ListAsync(string? search, bool? isActive, int skip, int take, CancellationToken ct = default) => Task.FromResult(((IReadOnlyList<User>)Array.Empty<User>(), 0));
        public Task RemoveRoleAsync(UserRole role, CancellationToken ct = default) => Task.CompletedTask;
        public Task AssignRoleAsync(UserRole role, CancellationToken ct = default) => Task.CompletedTask;
        public Task AddRefreshTokenAsync(RefreshToken token, CancellationToken ct = default) => Task.CompletedTask;
        public Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash, CancellationToken ct = default) => Task.FromResult<RefreshToken?>(null);
        public Task<IReadOnlyList<RefreshToken>> GetActiveRefreshTokensAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<RefreshToken>>(Array.Empty<RefreshToken>());

        public Task<(IReadOnlyList<UserRole> Items, int TotalCount)> ListRoleRequestsAsync(string? status, string? search, string? role, int skip, int take, CancellationToken ct = default) => Task.FromResult(((IReadOnlyList<UserRole>)Array.Empty<UserRole>(), 0));

        public Task<UserRole?> GetRoleAssignmentAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<UserRole?>(null);
    }

    private static (SecurityStampValidator validator, FakeUserRepository repo) Build()
    {
        var cache = new MemoryCache(Options.Create(new MemoryCacheOptions()));
        var repo = new FakeUserRepository();
        return (new SecurityStampValidator(repo, cache), repo);
    }

    [Fact]
    public async Task MatchingStamp_IsValid()
    {
        var (validator, repo) = Build();
        var id = Guid.NewGuid();
        repo.Set(id, "stamp-a");

        Assert.True(await validator.IsValidAsync(id, "stamp-a"));
    }

    [Fact]
    public async Task MismatchedStamp_IsInvalid()
    {
        var (validator, repo) = Build();
        var id = Guid.NewGuid();
        repo.Set(id, "stamp-a");

        Assert.False(await validator.IsValidAsync(id, "stamp-b"));
    }

    [Fact]
    public async Task EmptyTokenStamp_IsInvalid()
    {
        var (validator, _) = Build();

        Assert.False(await validator.IsValidAsync(Guid.NewGuid(), null));
    }

    [Fact]
    public async Task MissingUser_IsInvalid()
    {
        var (validator, _) = Build();

        Assert.False(await validator.IsValidAsync(Guid.NewGuid(), "whatever"));
    }

    [Fact]
    public async Task Invalidate_ForcesReloadOfNewStamp()
    {
        var (validator, repo) = Build();
        var id = Guid.NewGuid();
        repo.Set(id, "stamp-a");

        Assert.True(await validator.IsValidAsync(id, "stamp-a")); // کش می‌شود stamp-a

        repo.Set(id, "stamp-b"); // در DB عوض شد
        Assert.True(await validator.IsValidAsync(id, "stamp-a")); // هنوز کش قدیمی → valid

        validator.Invalidate(id); // ابطال نشست

        Assert.False(await validator.IsValidAsync(id, "stamp-a")); // حالا reload → stamp-b
        Assert.True(await validator.IsValidAsync(id, "stamp-b"));
    }
}
