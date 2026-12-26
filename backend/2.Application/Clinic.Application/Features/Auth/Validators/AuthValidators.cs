using FluentValidation;
using Clinic.Application.Common.Helpers;
using Clinic.Application.Features.Auth.DTOs;

namespace Clinic.Application.Features.Auth.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.emailRequired"))
            .MaximumLength(256).WithMessage(ApiResponseHelper.Localize("auth.validation.emailMaxLength"))
            .EmailAddress().WithMessage(ApiResponseHelper.Localize("auth.validation.emailInvalid"));

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.passwordRequired"))
            .MinimumLength(8).WithMessage(ApiResponseHelper.Localize("auth.validation.passwordMinLength"))
            .MaximumLength(128).WithMessage(ApiResponseHelper.Localize("auth.validation.passwordMaxLength"));
    }
}

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.refreshTokenRequired"))
            .MaximumLength(512)
            .WithMessage(ApiResponseHelper.Localize("auth.validation.refreshTokenInvalid"));
    }
}

/// <summary>
/// اعتبارسنجی «شکل» شمارهٔ موبایل. نرمال‌سازی و قاعدهٔ نهایی در دامنه است
/// (<c>MobileNumbers.Require</c>)؛ این‌جا فقط جلوی ورودی خالی/بزرگ را می‌گیریم
/// تا خطا با پیام فیلد بیاید، نه استثنا.
/// </summary>
public sealed class RequestOtpRequestValidator : AbstractValidator<RequestOtpRequest>
{
    public RequestOtpRequestValidator()
    {
        RuleFor(x => x.Mobile)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.mobileRequired"))
            .MaximumLength(20).WithMessage(ApiResponseHelper.Localize("auth.validation.mobileInvalid"));

        RuleFor(x => x.Purpose)
            .MaximumLength(32).WithMessage(ApiResponseHelper.Localize("auth.validation.purposeInvalid"));
    }
}

public sealed class VerifyOtpRequestValidator : AbstractValidator<VerifyOtpRequest>
{
    public VerifyOtpRequestValidator()
    {
        RuleFor(x => x.Mobile)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.mobileRequired"))
            .MaximumLength(20).WithMessage(ApiResponseHelper.Localize("auth.validation.mobileInvalid"));

        RuleFor(x => x.Code)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.codeRequired"))
            .MaximumLength(8).WithMessage(ApiResponseHelper.Localize("auth.validation.codeInvalid"));

        RuleFor(x => x.Purpose)
            .MaximumLength(32).WithMessage(ApiResponseHelper.Localize("auth.validation.purposeInvalid"));
    }
}

public sealed class CompleteProfileRequestValidator : AbstractValidator<CompleteProfileRequest>
{
    public CompleteProfileRequestValidator()
    {
        RuleFor(x => x.RoleKey)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.roleRequired"))
            .MaximumLength(32).WithMessage(ApiResponseHelper.Localize("auth.validation.roleInvalid"));

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.fullNameRequired"))
            .MinimumLength(3).WithMessage(ApiResponseHelper.Localize("auth.validation.fullNameMinLength"))
            .MaximumLength(200)
            .WithMessage(ApiResponseHelper.Localize("auth.validation.fullNameMaxLength"));
    }
}

public sealed class CreateSensitiveChangeRequestValidator
    : AbstractValidator<CreateSensitiveChangeRequest>
{
    public CreateSensitiveChangeRequestValidator()
    {
        RuleFor(x => x.FieldKey)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.fieldRequired"))
            .MaximumLength(64).WithMessage(ApiResponseHelper.Localize("auth.validation.fieldInvalid"));

        RuleFor(x => x.NewValue)
            .NotEmpty().WithMessage(ApiResponseHelper.Localize("auth.validation.newValueRequired"))
            .MaximumLength(500)
            .WithMessage(ApiResponseHelper.Localize("auth.validation.newValueMaxLength"));
    }
}
