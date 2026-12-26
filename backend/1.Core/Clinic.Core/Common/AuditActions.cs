namespace Clinic.Core.Common;

/// <summary>
/// کاتالوگ رویدادهای حسابرسی.
///
/// <para>
/// ⚠️ چرا کلاس ثابت و نه رشتهٔ خام در هر UseCase: رشتهٔ خام غلط تایپ‌شده
/// کامپایل می‌شود ولی هیچ‌وقت در فیلتر پنل مدیریت پیدا نمی‌شود. با کاتالوگ،
/// هم autocomplete داری هم می‌توانی در تست بررسی کنی همهٔ کلیدهای مصرف‌شده
/// در فهرست هستند.
/// </para>
/// </summary>
public static class AuditActions
{
    public const string LoginSucceeded = "Auth.LoginSucceeded";
    public const string LoginFailed = "Auth.LoginFailed";
    public const string Logout = "Auth.Logout";
    public const string TokenRefreshed = "Auth.TokenRefreshed";
    public const string AccessDenied = "Security.AccessDenied";

    public const string FileUploaded = "Files.Uploaded";
    public const string FileDeleted = "Files.Deleted";

    public const string OtpRequested = "Auth.OtpRequested";
    public const string ProfileCompleted = "Auth.ProfileCompleted";
    public const string ProfileUpdated = "Auth.ProfileUpdated";
    public const string SensitiveChangeRequested = "Auth.SensitiveChangeRequested";

    public const string CompanyCreated = "Companies.Created";
    public const string ChecklistActionsDispatched = "Checklists.ActionsDispatched";
    public const string CompanyVerified = "Companies.Verified";

    public const string FarmCreated = "Farms.Created";
    public const string FarmProfileUpdated = "Farms.ProfileUpdated";
    public const string ProviderProfileUpdated = "Providers.ProfileUpdated";
    public const string ProviderDocumentCreated = "Providers.DocumentCreated";
    public const string ProviderDocumentUpdated = "Providers.DocumentUpdated";
    public const string ProviderDocumentDeleted = "Providers.DocumentDeleted";
    public const string CompanyProfileUpdated = "Companies.ProfileUpdated";

    public const string AppointmentBooked = "Appointments.Booked";
    public const string UserStatusChanged = "Users.StatusChanged";
    public const string UserSessionsRevoked = "Users.SessionsRevoked";
    public const string RoleAssigned = "Users.RoleAssigned";
    public const string RolePermissionsUpdated = "Users.RolePermissionsUpdated";

    /// <summary>همهٔ کلیدهای مجاز — برای اعتبارسنجی و مستندسازی.</summary>
    public static readonly IReadOnlyCollection<string> All = new[]
    {
        LoginSucceeded, LoginFailed, Logout, TokenRefreshed, AccessDenied,
        FileUploaded, FileDeleted,
        OtpRequested, ProfileCompleted, SensitiveChangeRequested,
        CompanyCreated, CompanyVerified, FarmCreated, AppointmentBooked,
        FarmProfileUpdated, ProviderProfileUpdated, ProviderDocumentCreated,
        ProviderDocumentUpdated, ProviderDocumentDeleted, CompanyProfileUpdated,
    };
}
