using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Clinic.Infrastructure.Common.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly Persistence.AppDbContext _context;

    public UserRepository(Persistence.AppDbContext context) => _context = context;

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        _context.Users
            .Include(user => user.RoleAssignments)
            .FirstOrDefaultAsync(user => user.Email == email, cancellationToken);

    public Task<User?> GetByMobileAsync(string mobile, CancellationToken cancellationToken = default) =>
        _context.Users
            .Include(user => user.RoleAssignments)
            .FirstOrDefaultAsync(user => user.Mobile == mobile, cancellationToken);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _context.Users
            .Include(user => user.RoleAssignments)
            .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public async Task<IReadOnlyList<User>> ListByIdsAsync(IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
            return Array.Empty<User>();

        return await _context.Users
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        _context.Users.AnyAsync(user => user.Email == email, cancellationToken);

    public Task<int> CountActiveAsync(CancellationToken cancellationToken = default) =>
        _context.Users.CountAsync(user => user.IsActive, cancellationToken);

    public Task<bool> MobileExistsAsync(string mobile, CancellationToken cancellationToken = default) =>
        _context.Users.AnyAsync(user => user.Mobile == mobile, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        await _context.Users.AddAsync(user, cancellationToken);

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> ListAsync(string? search,
        bool? isActive, int skip, int take, CancellationToken cancellationToken = default)
    {
        var query = _context.Users.AsNoTracking().Include(user => user.RoleAssignments).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(user => user.FullName.Contains(term)
                                        || user.Email.Contains(term)
                                        || (user.Mobile != null && user.Mobile.Contains(term)));
        }

        if (isActive is not null)
            query = query.Where(user => user.IsActive == isActive);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(user => user.CreatedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task RemoveRoleAsync(UserRole role, CancellationToken cancellationToken = default)
    {
        _context.UserRoles.Remove(role);
        return Task.CompletedTask;
    }

    public async Task AssignRoleAsync(UserRole role,
        CancellationToken cancellationToken = default) =>
        await _context.UserRoles.AddAsync(role, cancellationToken);

    public async Task<(IReadOnlyList<UserRole> Items, int TotalCount)> ListRoleRequestsAsync(
        string? status, string? role, string? search, int skip, int take,
        CancellationToken cancellationToken = default)
    {
        var query = _context.UserRoles
            .AsNoTracking()
            .Include(item => item.User)
            .Where(item => item.Status != UserRoleStatuses.Active);

        if (!string.IsNullOrWhiteSpace(status))
            query = query.Where(item => item.Status == status.Trim());
        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(item => item.Role == role.Trim());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => (item.User != null && item.User.FullName.Contains(term))
                                        || (item.User != null && item.User.Mobile != null
                                            && item.User.Mobile.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(item => item.Status == UserRoleStatuses.Pending ? 0 : 1)
            .ThenByDescending(item => item.RequestedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<UserRole?> GetRoleAssignmentAsync(Guid id,
        CancellationToken cancellationToken = default) =>
        _context.UserRoles
            .Include(item => item.User)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task AddRefreshTokenAsync(RefreshToken token,
        CancellationToken cancellationToken = default) =>
        await _context.RefreshTokens.AddAsync(token, cancellationToken);

    public Task<RefreshToken?> GetRefreshTokenByHashAsync(string tokenHash,
        CancellationToken cancellationToken = default) =>
        _context.RefreshTokens
            .Include(token => token.User)
                .ThenInclude(user => user!.RoleAssignments)
            .FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> GetActiveRefreshTokensAsync(Guid userId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        return await _context.RefreshTokens
            .Where(token => token.UserId == userId
                            && token.RevokedAt == null
                            && token.ExpiresAt > now)
            .ToListAsync(cancellationToken);
    }
}
