using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Exceptions;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Features.Files.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>
/// پیوند یک فایل آپلودشده (آزمایش/تصویر/…) به پروندهٔ بیمار. فایل باید وجود
/// داشته باشد؛ حذف فیزیکی فایل مسئولیت این UseCase نیست.
/// </summary>
public sealed class AddPatientAttachmentUseCase
{
    private readonly IPatientRepository _patients;
    private readonly IClinicalRecordRepository _records;
    private readonly IMediaFileRepository _mediaFiles;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AddPatientAttachmentUseCase(IPatientRepository patients, IClinicalRecordRepository records,
        IMediaFileRepository mediaFiles, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _patients = patients;
        _records = records;
        _mediaFiles = mediaFiles;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<PatientAttachmentDto> ExecuteAsync(Guid patientId, PatientAttachmentRequest request,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.CareWrite);

        _ = await _patients.GetByIdAsync(patientId, cancellationToken)
            ?? throw new NotFoundException("بیمار پیدا نشد.");

        _ = await _mediaFiles.GetByIdAsync(request.MediaFileId, cancellationToken)
            ?? throw new NotFoundException("فایل پیدا نشد.");

        var attachment = PatientAttachment.Create(patientId, request.MediaFileId, request.Kind,
            request.EncounterId, request.Title, DateTime.UtcNow);

        await _records.AddAttachmentAsync(attachment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CareMapper.ToDto(attachment);
    }
}
