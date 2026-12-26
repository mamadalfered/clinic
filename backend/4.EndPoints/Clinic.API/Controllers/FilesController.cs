using Clinic.API.Common;
using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Files.DTOs;
using Clinic.Application.Features.Files.UseCases;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Files.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinic.API.Controllers;

/// <summary>آپلود، دریافت و حذف فایل — <c>api/files</c>.</summary>
[ApiController]
[Route("api/files")]
[Produces("application/json")]
public sealed class FilesController : ControllerBase
{
    private readonly UploadFileUseCase _upload;
    private readonly GetFileUseCase _get;
    private readonly DeleteFileUseCase _delete;
    private readonly ICurrentUser _currentUser;

    public FilesController(UploadFileUseCase upload, GetFileUseCase get, DeleteFileUseCase delete,
        ICurrentUser currentUser)
    {
        _upload = upload;
        _get = get;
        _delete = delete;
        _currentUser = currentUser;
    }

    /// <summary>آپلود یک فایل — چندبخشی، فیلد <c>file</c>.</summary>
    [HttpPost]
    [Authorize(Policy = PermissionKeys.PolicyPrefix + PermissionKeys.FilesUpload)]
    [EnableRateLimiting("upload-strict")]
    public async Task<IActionResult> Upload(IFormFile file,
        [FromForm] string? visibility, CancellationToken cancellationToken)
    {
        var request = new UploadFileRequest
        {
            Content = file?.OpenReadStream(),
            FileName = file?.FileName,
            ContentType = file?.ContentType,
            Visibility = string.Equals(visibility, "private", StringComparison.OrdinalIgnoreCase)
                ? MediaVisibility.Private
                : MediaVisibility.Public,
        };

        var result = await _upload.ExecuteAsync(request, _currentUser.UserId ?? Guid.Empty,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(), cancellationToken);

        return Ok(ApiResponseHelper.Created(result));
    }

    /// <summary>دریافت فایل با شناسه.</summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var canManageAll = User.HasClaim(AuthClaims.Permission, PermissionKeys.FilesManage);

        var content = await _get.ExecuteAsync(id, _currentUser.UserId, canManageAll, cancellationToken);
        return File(content.Content, content.File.ContentType, content.File.OriginalName);
    }

    /// <summary>حذف نرم فایل خود کاربر (یا مدیر).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PermissionKeys.PolicyPrefix + PermissionKeys.FilesUpload)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var canManageAll = User.HasClaim(AuthClaims.Permission, PermissionKeys.FilesManage);

        await _delete.ExecuteAsync(id, _currentUser.UserId ?? Guid.Empty, canManageAll,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(), cancellationToken);

        return Ok(ApiResponseHelper.Success());
    }
}
