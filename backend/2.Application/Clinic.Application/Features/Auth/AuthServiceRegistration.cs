using Clinic.Application.Features.Auth.UseCases;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Application.Features.Auth;

/// <summary>ثبت UseCaseهای احراز هویت — همه Scoped.</summary>
public static class AuthServiceRegistration
{
    public static IServiceCollection AddAuthUseCases(this IServiceCollection services)
    {
        services.AddScoped<LoginUseCase>();
        services.AddScoped<RefreshTokenUseCase>();
        services.AddScoped<LogoutUseCase>();
        services.AddScoped<GetCurrentUserUseCase>();
        services.AddScoped<UpdateMyProfileUseCase>();

        // OTP و نقش‌ها (ADR-015)
        services.AddScoped<RequestOtpUseCase>();
        services.AddScoped<VerifyOtpUseCase>();
        services.AddScoped<CompleteProfileUseCase>();
        services.AddScoped<ListRolesUseCase>();

        // تغییر فیلد حساس (صف تأیید سوپرادمین)
        services.AddScoped<CreateSensitiveChangeUseCase>();
        services.AddScoped<ListMySensitiveChangesUseCase>();

        /* ⚠️ Validatorها این‌جا ثبت نمی‌شوند. ثبت در API با اسکن اسمبلی
           انجام می‌شود؛ ثبت دوباره این‌جا یعنی هر پیام اعتبارسنجی دو بار
           اجرا و دو بار نمایش داده می‌شود. */

        return services;
    }
}
