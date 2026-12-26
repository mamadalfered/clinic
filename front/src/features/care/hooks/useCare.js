import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useTranslation } from 'react-i18next';
import { QUERY_KEYS } from '@/core/api/queryKeys';
import { toast } from '@/core/ui/toast.store';
import { careApi } from '@/features/care/services/careApi';
import { SPECIALTY_OPTIONS } from '@/shared/config/specialties';

/** قلاب‌های پذیرش کلینیک — همه از `QUERY_KEYS.care` می‌آیند. */

export const usePatients = (params = {}) =>
  useQuery({
    queryKey: QUERY_KEYS.care.patients(params),
    queryFn: () => careApi.patients(params),
    staleTime: 30_000,
  });

export const usePatientHistory = (patientId) =>
  useQuery({
    queryKey: QUERY_KEYS.care.patientHistory(patientId),
    queryFn: () => careApi.patientHistory(patientId),
    enabled: Boolean(patientId),
  });

export const useDoctors = (params = {}) =>
  useQuery({
    queryKey: QUERY_KEYS.care.doctors(params),
    queryFn: () => careApi.doctors(params),
    staleTime: 60_000,
  });

export const useServices = (params = {}) =>
  useQuery({
    queryKey: QUERY_KEYS.care.services(params),
    queryFn: () => careApi.services(params),
    staleTime: 60_000,
  });

/* ---------- کاتالوگ تخصص‌ها ---------- */

export const useSpecialties = () =>
  useQuery({ queryKey: QUERY_KEYS.care.specialties(), queryFn: () => careApi.specialties(), staleTime: 60_000 });

export const usePublicSpecialties = () =>
  useQuery({ queryKey: QUERY_KEYS.public.specialties(), queryFn: () => careApi.publicSpecialties(), staleTime: 60_000 });

/** گزینه‌های تخصص برای رزرو/فرم‌ها — از API، با بازگشت به کاتالوگ ثابت در حالت بارگذاری/خالی. */
export const useSpecialtyOptions = () => {
  const query = usePublicSpecialties();
  const data = query.data;
  if (Array.isArray(data) && data.length > 0) {
    return data.map((s) => ({ key: s.key, title: s.title, icon: s.icon }));
  }
  return SPECIALTY_OPTIONS.map((opt) => ({ ...opt, title: null }));
};

const invalidateSpecialties = (queryClient) => {
  queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.specialties() });
  queryClient.invalidateQueries({ queryKey: QUERY_KEYS.public.specialties() });
  queryClient.invalidateQueries({ queryKey: ['care'] });
};

export const useCreateSpecialty = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload) => careApi.createSpecialty(payload),
    onSuccess: () => {
      toast.success(t('specialties.created'));
      invalidateSpecialties(queryClient);
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useUpdateSpecialty = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, payload }) => careApi.updateSpecialty(id, payload),
    onSuccess: () => {
      toast.success(t('specialties.saved'));
      invalidateSpecialties(queryClient);
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useDeleteSpecialty = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id) => careApi.deleteSpecialty(id),
    onSuccess: () => {
      toast.success(t('specialties.deleted'));
      invalidateSpecialties(queryClient);
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useDoctorSchedule = (doctorId) =>
  useQuery({
    queryKey: QUERY_KEYS.care.schedule(doctorId),
    queryFn: () => careApi.schedule(doctorId),
    enabled: Boolean(doctorId),
  });

export const useDoctorSlots = (doctorId, date) =>
  useQuery({
    queryKey: QUERY_KEYS.care.slots(doctorId, date),
    queryFn: () => careApi.slots(doctorId, date),
    enabled: Boolean(doctorId && date),
    staleTime: 15_000,
    refetchInterval: 20_000,
  });

export const useAppointments = (params = {}) =>
  useQuery({
    queryKey: QUERY_KEYS.care.appointments(params),
    queryFn: () => careApi.appointments(params),
    staleTime: 15_000,
  });

const invalidatePatients = (queryClient) =>
  queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.all });

export const useCreatePatient = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload) => careApi.createPatient(payload),
    onSuccess: () => {
      toast.success(t('patients.created'));
      invalidatePatients(queryClient);
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useCreateDoctor = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload) => careApi.createDoctor(payload),
    onSuccess: () => {
      toast.success(t('doctors.created'));
      invalidatePatients(queryClient);
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useSetSchedule = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ doctorId, slots }) => careApi.setSchedule(doctorId, slots),
    onSuccess: () => {
      toast.success(t('schedule.saved'));
      invalidatePatients(queryClient);
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useBookAppointment = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (payload) => careApi.book(payload),
    onSuccess: () => {
      toast.success(t('appointments.booked'));
      invalidatePatients(queryClient);
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useCancelAppointment = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, reason }) => careApi.cancel(id, reason),
    onSuccess: () => {
      toast.success(t('appointments.cancelled'));
      invalidatePatients(queryClient);
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

/* ---------- عمومی: رزرو آنلاین بیمار ---------- */

export const usePublicDoctors = (params = {}) =>
  useQuery({
    queryKey: QUERY_KEYS.public.doctors(params),
    queryFn: () => careApi.publicDoctors(params),
    staleTime: 60_000,
  });

export const usePublicServices = (params = {}) =>
  useQuery({
    queryKey: QUERY_KEYS.public.services(params),
    queryFn: () => careApi.publicServices(params),
    staleTime: 60_000,
  });

export const usePublicAvailability = (doctorId, date) =>
  useQuery({
    queryKey: QUERY_KEYS.public.availability(doctorId, date),
    queryFn: () => careApi.publicAvailability(doctorId, date),
    enabled: Boolean(doctorId && date),
    staleTime: 15_000,
    refetchInterval: 20_000,
  });

export const useOnlineBook = () => {
  const { t } = useTranslation('care');
  return useMutation({
    mutationFn: (payload) => careApi.publicBook(payload),
    onSuccess: () => toast.success(t('booking.done')),
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

/* ---------- بالینی: ویزیت و نسخه ---------- */

export const usePatientEncounters = (patientId) =>
  useQuery({
    queryKey: QUERY_KEYS.care.encounters(patientId),
    queryFn: () => careApi.encounters(patientId),
    enabled: Boolean(patientId),
  });

export const useEncounterPrescriptions = (encounterId) =>
  useQuery({
    queryKey: QUERY_KEYS.care.prescriptions(encounterId),
    queryFn: () => careApi.prescriptions(encounterId),
    enabled: Boolean(encounterId),
  });

export const useCreateEncounter = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ patientId, payload }) => careApi.createEncounter(patientId, payload),
    onSuccess: (_data, variables) => {
      toast.success(t('encounters.created'));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.encounters(variables.patientId) });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useCreatePrescription = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ encounterId, payload }) => careApi.createPrescription(encounterId, payload),
    onSuccess: (_data, variables) => {
      toast.success(t('prescriptions.created'));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.prescriptions(variables.encounterId) });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

/* ---------- صف پذیرش (polling) ---------- */

export const useMyAppointments = () =>
  useQuery({
    queryKey: QUERY_KEYS.care.myAppointments,
    queryFn: () => careApi.myAppointments(),
  });

export const useScheduleExceptions = (doctorId) =>
  useQuery({
    queryKey: QUERY_KEYS.care.exceptions(doctorId),
    queryFn: () => careApi.exceptions(doctorId),
    enabled: Boolean(doctorId),
  });

export const usePatientInvoices = (patientId) =>
  useQuery({
    queryKey: QUERY_KEYS.care.invoices(patientId),
    queryFn: () => careApi.invoices(patientId),
    enabled: Boolean(patientId),
  });

export const useExpenses = () =>
  useQuery({ queryKey: QUERY_KEYS.care.expenses(), queryFn: () => careApi.expenses() });

export const useCreateInvoice = (patientId) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload) => careApi.createInvoice(patientId, payload),
    onSuccess: () => {
      toast.success(t('billing.invoiceCreated'));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.invoices(patientId) });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useRecordPayment = (patientId) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload) => careApi.recordPayment(patientId, payload),
    onSuccess: () => {
      toast.success(t('billing.paymentRecorded'));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.invoices(patientId) });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useAddExpense = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload) => careApi.addExpense(payload),
    onSuccess: () => {
      toast.success(t('billing.expenseAdded'));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.expenses() });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useAddScheduleException = (doctorId) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload) => careApi.addException(doctorId, payload),
    onSuccess: () => {
      toast.success(t('schedule.exceptionAdded'));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.exceptions(doctorId) });
      queryClient.invalidateQueries({ queryKey: ['care'] });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useRemoveScheduleException = (doctorId) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id) => careApi.removeException(id),
    onSuccess: () => {
      toast.success(t('schedule.exceptionRemoved'));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.exceptions(doctorId) });
      queryClient.invalidateQueries({ queryKey: ['care'] });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useQueueState = (doctorId) =>
  useQuery({
    queryKey: QUERY_KEYS.care.queue(doctorId),
    queryFn: () => careApi.queueState(doctorId),
    enabled: Boolean(doctorId),
    refetchInterval: 4000,
  });

export const useQueueBoard = (doctorId) =>
  useQuery({
    queryKey: QUERY_KEYS.public.board(doctorId),
    queryFn: () => careApi.publicBoard(doctorId),
    enabled: Boolean(doctorId),
    refetchInterval: 5000,
  });

const invalidateQueue = (queryClient, doctorId) =>
  queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.queue(doctorId) });

export const useQueueActions = (doctorId) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  const onSuccess = () => {
    toast.success(t('queue.updated'));
    invalidateQueue(queryClient, doctorId);
    queryClient.invalidateQueries({ queryKey: QUERY_KEYS.public.board(doctorId) });
  };
  const onError = (error) => toast.error(error?.message ?? t('common.saveFailed'));

  return {
    enqueue: useMutation({ mutationFn: (payload) => careApi.enqueue(doctorId, payload), onSuccess, onError }),
    checkIn: useMutation({ mutationFn: (id) => careApi.checkIn(id), onSuccess, onError }),
    callNext: useMutation({ mutationFn: () => careApi.callNext(doctorId), onSuccess, onError }),
    start: useMutation({ mutationFn: (id) => careApi.startConsult(id), onSuccess, onError }),
    finish: useMutation({ mutationFn: ({ id, minutes }) => careApi.finishConsult(id, minutes), onSuccess, onError }),
    absent: useMutation({ mutationFn: (id) => careApi.markAbsent(id), onSuccess, onError }),
  };
};

/* ---------- پروندهٔ ساخت‌یافته ---------- */

export const usePatientSummary = (patientId) =>
  useQuery({
    queryKey: QUERY_KEYS.care.patientSummary(patientId),
    queryFn: () => careApi.patientSummary(patientId),
    enabled: Boolean(patientId),
  });

const useRecordMutation = (mutationFn, successKey, patientId) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn,
    onSuccess: () => {
      toast.success(t(successKey));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.patientSummary(patientId) });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useSetBloodType = (patientId) =>
  useRecordMutation((bloodType) => careApi.setBloodType(patientId, bloodType), 'record.saved', patientId);

export const useAddAllergy = (patientId) =>
  useRecordMutation((payload) => careApi.addAllergy(patientId, payload), 'record.added', patientId);
export const useRemoveAllergy = (patientId) =>
  useRecordMutation((id) => careApi.removeAllergy(id), 'record.removed', patientId);

export const useAddCondition = (patientId) =>
  useRecordMutation((payload) => careApi.addCondition(patientId, payload), 'record.added', patientId);
export const useRemoveCondition = (patientId) =>
  useRecordMutation((id) => careApi.removeCondition(id), 'record.removed', patientId);

export const useAddFamilyHistory = (patientId) =>
  useRecordMutation((payload) => careApi.addFamilyHistory(patientId, payload), 'record.added', patientId);
export const useRemoveFamilyHistory = (patientId) =>
  useRecordMutation((id) => careApi.removeFamilyHistory(id), 'record.removed', patientId);

export const useAddAttachment = (patientId) =>
  useRecordMutation((payload) => careApi.addAttachment(patientId, payload), 'record.added', patientId);
export const useRemoveAttachment = (patientId) =>
  useRecordMutation((id) => careApi.removeAttachment(id), 'record.removed', patientId);

/* ---------- گزارش/داشبورد ---------- */

export const useDashboard = (params = {}) =>
  useQuery({ queryKey: QUERY_KEYS.reports.dashboard(params), queryFn: () => careApi.dashboard(params), staleTime: 30_000 });

export const useRevenueTrend = (params = {}) =>
  useQuery({ queryKey: QUERY_KEYS.reports.revenue(params), queryFn: () => careApi.revenueTrend(params), staleTime: 30_000 });

export const useAppointmentsTrend = (params = {}) =>
  useQuery({ queryKey: QUERY_KEYS.reports.appointments(params), queryFn: () => careApi.appointmentsTrend(params), staleTime: 30_000 });

export const useDoctorPerformance = (params = {}) =>
  useQuery({ queryKey: QUERY_KEYS.reports.doctors(params), queryFn: () => careApi.doctorPerformance(params), staleTime: 30_000 });

/* ---------- ماژول‌های تخصصی ---------- */

export const useDentalEntries = (encounterId) =>
  useQuery({ queryKey: QUERY_KEYS.care.dental(encounterId), queryFn: () => careApi.dental(encounterId), enabled: Boolean(encounterId) });

export const usePregnancies = (patientId) =>
  useQuery({ queryKey: QUERY_KEYS.care.pregnancies(patientId), queryFn: () => careApi.pregnancies(patientId), enabled: Boolean(patientId) });

export const useUltrasoundReports = (patientId) =>
  useQuery({ queryKey: QUERY_KEYS.care.ultrasound(patientId), queryFn: () => careApi.ultrasound(patientId), enabled: Boolean(patientId) });

const useSpecialtyMutation = (mutationFn, patientId) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn,
    onSuccess: () => {
      toast.success(t('specialty.saved'));
      if (patientId) {
        queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.pregnancies(patientId) });
        queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.ultrasound(patientId) });
      }
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useAddDental = (encounterId) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload) => careApi.addDental(encounterId, payload),
    onSuccess: () => {
      toast.success(t('specialty.saved'));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.dental(encounterId) });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};
export const useRemoveDental = (encounterId) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id) => careApi.removeDental(id),
    onSuccess: () => {
      toast.success(t('specialty.removed'));
      queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.dental(encounterId) });
    },
    onError: (error) => toast.error(error?.message ?? t('common.saveFailed')),
  });
};

export const useCreatePregnancy = (patientId) => useSpecialtyMutation((payload) => careApi.createPregnancy(patientId, payload), patientId);
export const useAddPrenatal = (patientId) => useSpecialtyMutation((payload) => careApi.addPrenatal(payload.pregnancyId, payload), patientId);
export const useSetPregnancyStatus = (patientId) => useSpecialtyMutation(({ pregnancyId, status }) => careApi.setPregnancyStatus(pregnancyId, status), patientId);
export const useAddUltrasound = (patientId) => useSpecialtyMutation((payload) => careApi.addUltrasound(patientId, payload), patientId);
export const useRemoveUltrasound = (patientId) => useSpecialtyMutation((id) => careApi.removeUltrasound(id), patientId);

/* ---------- لیست انتظار (waitlist) ---------- */
export const useWaitlist = (params = {}) =>
  useQuery({ queryKey: QUERY_KEYS.care.waitlist(params), queryFn: () => careApi.waitlist(params), staleTime: 15000 });

export const useAddWaitlist = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (payload) => careApi.addWaitlist(payload),
    onSuccess: () => { toast.success(t('waitlist.added')); queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.waitlist({}) }); },
    onError: (e) => toast.error(e?.message || t('waitlist.error')),
  });
};

export const useSetWaitlistStatus = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, status }) => careApi.setWaitlistStatus(id, status),
    onSuccess: () => { toast.success(t('waitlist.updated')); queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.waitlist({}) }); },
    onError: (e) => toast.error(e?.message || t('waitlist.error')),
  });
};

export const useRemoveWaitlist = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id) => careApi.removeWaitlist(id),
    onSuccess: () => { toast.success(t('waitlist.removed')); queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.waitlist({}) }); },
    onError: (e) => toast.error(e?.message || t('waitlist.error')),
  });
};

/* ---------- موجودی انبار ---------- */
export const useInventory = (params = {}) =>
  useQuery({ queryKey: QUERY_KEYS.care.inventory(params), queryFn: () => careApi.inventory(params), staleTime: 15000 });

const useInventoryMutation = (fn, successKey) => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: fn,
    onSuccess: () => { if (successKey) toast.success(t(successKey)); queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.inventory({}) }); },
    onError: (e) => toast.error(e?.message || t('inventory.error')),
  });
};

export const useCreateInventory = () => useInventoryMutation((payload) => careApi.createInventory(payload), 'inventory.created');
export const useUpdateInventory = () => useInventoryMutation(({ id, ...payload }) => careApi.updateInventory(id, payload), 'inventory.saved');
export const useAdjustStock = () => useInventoryMutation(({ id, direction, amount }) => careApi.adjustStock(id, direction, amount), 'inventory.adjusted');

/* ---------- تکرار نسخه (refill) ---------- */
export const useIssueRefill = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ prescriptionId, itemId }) => careApi.issueRefill(prescriptionId, itemId),
    onSuccess: () => { toast.success(t('prescriptions.refilled')); queryClient.invalidateQueries({ queryKey: ['care'] }); },
    onError: (e) => toast.error(e?.message || t('prescriptions.error')),
  });
};

/* ---------- تاریخچهٔ دارویی + تماس اضطراری ---------- */
export const usePatientMedications = (patientId) =>
  useQuery({
    queryKey: QUERY_KEYS.care.medications(patientId),
    queryFn: () => careApi.patientMedications(patientId),
    enabled: Boolean(patientId),
    staleTime: 20000,
  });

export const useSetEmergencyContact = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ patientId, emergencyContact }) => careApi.setEmergencyContact(patientId, emergencyContact),
    onSuccess: () => { toast.success(t('record.saved')); queryClient.invalidateQueries({ queryKey: ['care'] }); },
    onError: (e) => toast.error(e?.message || t('record.error')),
  });
};

/* ---------- تغییر زمان نوبت ---------- */
export const useRescheduleAppointment = () => {
  const { t } = useTranslation('care');
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ id, startAtUtc }) => careApi.reschedule(id, startAtUtc),
    onSuccess: () => { toast.success(t('appointments.rescheduled')); queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.all }); },
    onError: (e) => toast.error(e?.message || t('appointments.error')),
  });
};

/** پنل پزشک: رکورد پزشکِ متصل به حساب جاری + لینک خودکار با موبایل. */
export const useMyDoctor = () =>
  useQuery({
    queryKey: QUERY_KEYS.care.myDoctor,
    queryFn: () => careApi.myDoctor(),
    retry: false,
    staleTime: 60_000,
  });

export const useLinkMyDoctor = () => {
  const queryClient = useQueryClient();
  const { t } = useTranslation('care');
  return useMutation({
    mutationFn: () => careApi.linkMyDoctor(),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: QUERY_KEYS.care.myDoctor }),
    onError: (e) => toast.error(e?.message || t('doctor.linkFailed')),
  });
};

