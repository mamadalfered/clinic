using Microsoft.AspNetCore.SignalR;

namespace Clinic.API.Hubs;

/// <summary>
/// هاب صف زنده. هر کلاینت (پنل منشی/پزشک یا نمایشگر سالن) با گروه یک پزشک عضو می‌شود
/// و هنگام تغییر صف، رویداد سبک <c>queueChanged</c> را دریافت می‌کند.
///
/// <para>
/// دسترسی ناشناس مجاز است چون این رویداد هیچ داده‌ای حمل نمی‌کند (فقط <c>doctorId</c> و دلیل)؛
/// دادهٔ واقعی از endpointهای احراز/مجوزمحور واکشی می‌شود. پس نشت PII رخ نمی‌دهد.
/// </para>
/// </summary>
public sealed class QueueHub : Hub
{
    public const string Route = "/hubs/queue";
    public const string QueueChangedEvent = "queueChanged";

    private static string Group(Guid doctorId) => $"queue:{doctorId:N}";

    /// <summary>عضویت کلاینت در گروه تغییرات صف یک پزشک.</summary>
    public Task JoinDoctorAsync(Guid doctorId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, Group(doctorId), Context.ConnectionAborted);

    /// <summary>خروج از گروه یک پزشک.</summary>
    public Task LeaveDoctorAsync(Guid doctorId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(doctorId), Context.ConnectionAborted);
}
