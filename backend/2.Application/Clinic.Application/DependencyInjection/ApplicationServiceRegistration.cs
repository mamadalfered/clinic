using Clinic.Application.Features.Auth;
using Clinic.Application.Features.Care;
using Clinic.Application.Features.Files;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Application.DependencyInjection;

/// <summary>
/// نقطهٔ ثبت وابستگی‌های لایهٔ Application.
///
/// <para>
/// ⚠️ هر feature فایل ثبت خودش را دارد (<c>CareServiceRegistration</c>) و
/// این‌جا فقط صدا زده می‌شود. یک UseCase که ثبت نشود، در زمان کامپایل سبز
/// است ولی اولین درخواست ۵۰۰ می‌دهد.
/// </para>
/// </summary>
public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddAuthUseCases();
        services.AddFileUseCases();
        services.AddCareUseCases();

        return services;
    }
}
