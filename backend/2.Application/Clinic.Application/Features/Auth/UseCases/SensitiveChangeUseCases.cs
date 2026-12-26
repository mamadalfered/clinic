using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Auth.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Auth.Entities;
using Clinic.Core.Features.Auth.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;
using Clinic.Core.Interfaces.Services;

namespace Clinic.Application.Features.Auth.UseCases;

/// <summary>
/// ثبت درخواست تغییر فیلد حساس — <c>POST /api/users/me/sensitive-changes</c>.
///
/// <para>
/// ⚠️ تغییر مستقیم اعمال نمی‌شود؛ فقط درخواست ثبت و مقدار فعلی به‌عنوان
/// «قبل» نگه داشته می‌شود. اگر مستقیم اعمال می‌شد، تأیید سوپرادمین (الزام
/// مستند دامنه) بی‌معنا بود.
/// </para>
/// </summary>
public sealed class CreateSensitiveChangeUseCase
{
    private readonly IUserRepository _users;
    private readonly ISensitiveChangeRequestRepository _requests;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditLogService _auditLog;

    public CreateSensitiveChangeUseCase(IUserRepository users,
        ISensitiveChangeRequestRepository requests, IUnitOfWork unitOfWork,
        IAuditLogService auditLog)
    {
        _users = users;
        _requests = requests;
        _unitOfWork = unitOfWork;
        _auditLog = auditLog;
    }

    public async Task<SensitiveChangeDto> ExecuteAsync(CreateSensitiveChangeRequest request,
        Guid userId, string? ipAddress, string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException(ApiResponseHelper.Localize("auth.userNotFound"));

        var fieldKey = (request.FieldKey ?? string.Empty).Trim();
        var oldValue = fieldKey switch
        {
            SensitiveChangeFields.FullName => user.FullName,
            SensitiveChangeFields.Mobile => user.Mobile,
            _ => null,
        };

        var entity = SensitiveChangeRequest.Create(userId, fieldKey, oldValue,
            request.NewValue, DateTime.UtcNow);

        await _requests.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditLog.LogAsync(userId, AuditActions.SensitiveChangeRequested,
            nameof(SensitiveChangeRequest), entity.Id.ToString(),
            $"درخواست تغییر «{entity.FieldKey}» ثبت شد و در صف تأیید است.",
            ipAddress, userAgent, cancellationToken);

        return AuthMapper.ToDto(entity);
    }
}

/// <summary>
/// فهرست درخواست‌های تغییر حساس خود کاربر — <c>GET /api/users/me/sensitive-changes</c>.
/// </summary>
public sealed class ListMySensitiveChangesUseCase
{
    private readonly ISensitiveChangeRequestRepository _requests;

    public ListMySensitiveChangesUseCase(ISensitiveChangeRequestRepository requests) =>
        _requests = requests;

    public async Task<IReadOnlyList<SensitiveChangeDto>> ExecuteAsync(Guid userId,
        CancellationToken cancellationToken = default)
    {
        var requests = await _requests.ListByOwnerAsync(userId, cancellationToken);
        return requests.Select(AuthMapper.ToDto).ToList();
    }
}
