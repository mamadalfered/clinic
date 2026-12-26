namespace Clinic.Core.Features.Care.Entities;

/// <summary>نتیجهٔ تجمیعی: شمارش نوبت بر اساس وضعیت.</summary>
public sealed record StatusCount(string Status, int Count);

/// <summary>عملکرد یک پزشک در بازه: تعداد نوبت، انجام‌شده، نیامده و درآمد.</summary>
public sealed record DoctorPerformance(Guid DoctorId, string DoctorName, int Appointments,
    int Completed, int NoShow, decimal Revenue);

/// <summary>یک نقطهٔ روند درآمد (بر اساس روز).</summary>
public sealed record RevenuePoint(DateTime Day, decimal Amount);

/// <summary>یک نقطهٔ روند نوبت (بر اساس روز): کل، انجام‌شده، لغو/غیبت.</summary>
public sealed record AppointmentDayPoint(DateTime Day, int Total, int Completed, int Cancelled);
