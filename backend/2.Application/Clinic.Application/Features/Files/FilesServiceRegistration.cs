using Clinic.Application.Features.Files.UseCases;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Application.Features.Files;

/// <summary>
/// ثبت UseCaseهای فایل.
/// ⚠️ UseCaseِ ثبت‌نشده در زمان کامپایل سبز است ولی اولین درخواست ۵۰۰ می‌دهد.
/// </summary>
public static class FilesServiceRegistration
{
    public static IServiceCollection AddFileUseCases(this IServiceCollection services)
    {
        services.AddScoped<UploadFileUseCase>();
        services.AddScoped<GetFileUseCase>();
        services.AddScoped<DeleteFileUseCase>();

        return services;
    }
}
