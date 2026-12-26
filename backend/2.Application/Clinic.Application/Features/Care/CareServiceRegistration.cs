using Clinic.Application.Features.Care.UseCases;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Application.Features.Care;

/// <summary>ثبت UseCaseهای دامنهٔ کلینیک (بیمار، پزشک، خدمت، حضور، نوبت).</summary>
public static class CareServiceRegistration
{
    public static IServiceCollection AddCareUseCases(this IServiceCollection services)
    {
        services.AddScoped<ListPatientsUseCase>();
        services.AddScoped<CreatePatientUseCase>();
        services.AddScoped<GetPatientHistoryUseCase>();

        services.AddScoped<ListDoctorsUseCase>();
        services.AddScoped<CreateDoctorUseCase>();
        services.AddScoped<UpdateDoctorUseCase>();

        services.AddScoped<ListServicesUseCase>();
        services.AddScoped<CreateServiceUseCase>();

        // ---------- کاتالوگ تخصص‌ها ----------
        services.AddScoped<ListSpecialtiesUseCase>();
        services.AddScoped<ListPublicSpecialtiesUseCase>();
        services.AddScoped<CreateSpecialtyUseCase>();
        services.AddScoped<UpdateSpecialtyUseCase>();
        services.AddScoped<DeleteSpecialtyUseCase>();

        services.AddScoped<GetDoctorScheduleUseCase>();
        services.AddScoped<SetDoctorScheduleUseCase>();
        services.AddScoped<GetDoctorAvailabilityUseCase>();

        services.AddScoped<ListAppointmentsUseCase>();
        services.AddScoped<BookAppointmentUseCase>();
        services.AddScoped<CancelAppointmentUseCase>();
        services.AddScoped<RescheduleAppointmentUseCase>();

        // ---------- بالینی (ویزیت و نسخه) ----------
        services.AddScoped<CreateEncounterUseCase>();
        services.AddScoped<ListPatientEncountersUseCase>();
        services.AddScoped<CreatePrescriptionUseCase>();
        services.AddScoped<ListEncounterPrescriptionsUseCase>();

        // ---------- صف پذیرش ----------
        services.AddScoped<EnqueueUseCase>();
        services.AddScoped<CheckInUseCase>();
        services.AddScoped<CallNextUseCase>();
        services.AddScoped<StartConsultUseCase>();
        services.AddScoped<FinishConsultUseCase>();
        services.AddScoped<MarkAbsentUseCase>();
        services.AddScoped<GetQueueUseCase>();
        services.AddScoped<GetQueueBoardUseCase>();
        services.AddScoped<GetMyAppointmentsUseCase>();
        services.AddScoped<GetMyDoctorUseCase>();
        services.AddScoped<LinkMyDoctorUseCase>();

        // ---------- استثناهای برنامهٔ حضور ----------
        services.AddScoped<AddScheduleExceptionUseCase>();
        services.AddScoped<ListScheduleExceptionsUseCase>();
        services.AddScoped<RemoveScheduleExceptionUseCase>();

        // ---------- مالی/صندوق ----------
        services.AddScoped<CreateInvoiceUseCase>();
        services.AddScoped<RecordPaymentUseCase>();
        services.AddScoped<ListPatientInvoicesUseCase>();
        services.AddScoped<AddExpenseUseCase>();
        services.AddScoped<ListExpensesUseCase>();
        services.AddScoped<ListSmsLogsUseCase>();

        // ---------- عمومی (رزرو آنلاین بیمار) ----------
        services.AddScoped<ListPublicDoctorsUseCase>();
        services.AddScoped<ListPublicServicesUseCase>();
        services.AddScoped<GetPublicAvailabilityUseCase>();
        services.AddScoped<BookOnlineAppointmentUseCase>();

        // ---------- پروندهٔ ساخت‌یافته (آلرژی/بیماری/سابقه/پیوست/گروه‌خونی) ----------
        services.AddScoped<GetPatientSummaryUseCase>();
        services.AddScoped<AddPatientAllergyUseCase>();
        services.AddScoped<RemovePatientAllergyUseCase>();
        services.AddScoped<AddPatientConditionUseCase>();
        services.AddScoped<RemovePatientConditionUseCase>();
        services.AddScoped<AddPatientFamilyHistoryUseCase>();
        services.AddScoped<RemovePatientFamilyHistoryUseCase>();
        services.AddScoped<AddPatientAttachmentUseCase>();
        services.AddScoped<RemovePatientAttachmentUseCase>();
        services.AddScoped<SetPatientBloodTypeUseCase>();

        // ---------- گزارش/داشبورد ----------
        services.AddScoped<GetDashboardUseCase>();
        services.AddScoped<GetRevenueTrendUseCase>();
        services.AddScoped<GetAppointmentsTrendUseCase>();
        services.AddScoped<AddWaitlistUseCase>();
        services.AddScoped<ListWaitlistUseCase>();
        services.AddScoped<SetWaitlistStatusUseCase>();
        services.AddScoped<RemoveWaitlistUseCase>();
        services.AddScoped<CreateInventoryItemUseCase>();
        services.AddScoped<ListInventoryUseCase>();
        services.AddScoped<UpdateInventoryItemUseCase>();
        services.AddScoped<AdjustStockUseCase>();
        services.AddScoped<IssueRefillUseCase>();
        services.AddScoped<CheckInteractionsUseCase>();
        services.AddScoped<SetPatientEmergencyContactUseCase>();
        services.AddScoped<GetPatientMedicationsUseCase>();
        services.AddScoped<CreateInteractionRuleUseCase>();
        services.AddScoped<ListInteractionRulesUseCase>();
        services.AddScoped<GetDoctorPerformanceUseCase>();

        // ---------- ماژول‌های تخصصی ----------
        services.AddScoped<AddDentalEntryUseCase>();
        services.AddScoped<ListDentalEntriesUseCase>();
        services.AddScoped<RemoveDentalEntryUseCase>();
        services.AddScoped<CreatePregnancyUseCase>();
        services.AddScoped<ListPregnanciesUseCase>();
        services.AddScoped<AddPrenatalVisitUseCase>();
        services.AddScoped<SetPregnancyStatusUseCase>();
        services.AddScoped<AddUltrasoundUseCase>();
        services.AddScoped<ListUltrasoundUseCase>();
        services.AddScoped<RemoveUltrasoundUseCase>();

        return services;
    }
}
