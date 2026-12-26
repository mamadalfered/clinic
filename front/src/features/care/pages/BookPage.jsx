/* صفحهٔ رزرو آنلاین بیمار (عمومی) — مسیر: /book.
   انتخاب تخصص ← پزشک ← خدمت ← تاریخ شمسی ← اسلات آزاد ← نام و موبایل ← ثبت.
   بدون نیاز به ورود؛ رزرو با بیعانه در انتظار پرداخت (hold) ثبت می‌شود. */
import { useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { jalaliToGregorian } from '@/core/utils/jalali';
import { formatJalaliDateTime } from '@/core/utils/date';
import { formatNumber } from '@/core/utils/persianNumber';
import { JalaliDateInput } from '@/shared/ui/JalaliDateInput';
import {
  useOnlineBook,
  usePublicAvailability,
  usePublicDoctors,
  usePublicServices,
  useSpecialtyOptions,
} from '../hooks/useCare';
import { useSlotsLive } from '../hooks/useSlotsLive';

const blank = () => ({ specialty: '', doctorId: '', serviceId: '', jalali: '', slotUtc: '', fullName: '', mobile: '' });

const Field = ({ label, children }) => (
  <label className="flex flex-col gap-1.5">
    <span className="text-sm font-bold text-on-surface">{label}</span>
    {children}
  </label>
);

const selectClass =
  'h-12 w-full rounded-2xl border border-outline-variant/40 bg-surface-container-lowest px-3 text-base text-on-surface focus:border-primary focus:outline-none';

export default function BookPage() {
  const { t } = useTranslation('care');
  const navigate = useNavigate();
  const [form, setForm] = useState(blank);
  const [error, setError] = useState('');
  const [result, setResult] = useState(null);

  const specialtyParam = form.specialty ? { specialty: form.specialty } : {};
  const specialtyOptions = useSpecialtyOptions();
  const doctorsQuery = usePublicDoctors(specialtyParam);
  const servicesQuery = usePublicServices(specialtyParam);

  const gregorianDate = useMemo(() => {
    const parsed = jalaliToGregorian(form.jalali);
    return parsed ? parsed.toISOString().slice(0, 10) : '';
  }, [form.jalali]);

  const availabilityQuery = usePublicAvailability(form.doctorId, gregorianDate);
  useSlotsLive(form.doctorId);
  const onlineBook = useOnlineBook();

  const doctors = doctorsQuery.data ?? [];
  const services = servicesQuery.data ?? [];
  const slots = Array.isArray(availabilityQuery.data?.slots) ? availabilityQuery.data.slots : [];

  const set = (key) => (event) => setForm((prev) => ({ ...prev, [key]: event.target.value }));

  const submit = async (event) => {
    event.preventDefault();
    setError('');

    if (!form.specialty) return setError(t('booking.pickSpecialty'));
    if (!form.doctorId) return setError(t('booking.pickDoctor'));
    if (!form.slotUtc) return setError(t('booking.pickSlot'));
    if (form.fullName.trim().length < 3) return setError(t('booking.name'));
    if (form.mobile.trim().length !== 11) return setError(t('booking.mobile'));

    try {
      const data = await onlineBook.mutateAsync({
        doctorId: form.doctorId,
        serviceId: form.serviceId || null,
        startAtUtc: form.slotUtc,
        patientFullName: form.fullName.trim(),
        patientMobile: form.mobile.trim(),
      });
      setResult(data);
      setForm(blank());
    } catch {
      /* پیام سرور در toast است. */
    }
  };

  if (result) {
    const appt = result.appointment ?? {};
    return (
      <div className="mx-auto flex min-h-dvh max-w-md flex-col items-center justify-center px-5 py-10 text-center">
        <span className="flex h-20 w-20 items-center justify-center rounded-full bg-success/10">
          <span className="material-symbols-outlined text-[44px] text-success">check_circle</span>
        </span>
        <h1 className="mt-4 text-xl font-extrabold text-on-surface">{t('booking.doneTitle')}</h1>
        <p className="mt-1 text-sm text-on-surface-variant">{t('booking.doneBody')}</p>

        <div className="mt-5 w-full rounded-2xl bg-surface-container-lowest p-4 text-right shadow-sm">
          <p className="text-sm font-bold text-on-surface">{appt.doctorName}</p>
          <p className="mt-1 text-sm text-on-surface-variant">
            {appt.startAtUtc ? formatJalaliDateTime(appt.startAtUtc) : ''}
          </p>
          {result.requiresPayment ? (
            <p className="mt-2 text-sm font-bold text-warning">
              {t('booking.pendingPayment')} ({formatNumber(result.depositAmount)})
            </p>
          ) : (
            <p className="mt-2 text-sm text-on-surface-variant">{t('booking.payAtDesk')}</p>
          )}
        </div>

        <button
          type="button"
          onClick={() => navigate('/me')}
          className="mt-5 flex h-12 w-full items-center justify-center gap-2 rounded-2xl bg-primary text-sm font-extrabold text-on-primary active:scale-[0.98]"
        >
          <span className="material-symbols-outlined text-[20px]">list_alt</span>
          {t('booking.viewMine')}
        </button>
        <button
          type="button"
          onClick={() => setResult(null)}
          className="mt-3 text-sm font-medium text-primary hover:underline"
        >
          {t('booking.another')}
        </button>
      </div>
    );
  }

  return (
    <div className="mx-auto flex w-full max-w-md flex-col gap-4 px-4 pb-28 pt-6">
      <header>
        <h1 className="text-xl font-extrabold text-on-surface">{t('booking.title')}</h1>
        <p className="mt-0.5 text-sm text-on-surface-variant">{t('booking.subtitle')}</p>
      </header>

      <form onSubmit={submit} className="flex flex-col gap-4">
        <Field label={t('booking.stepSpecialty')}>
          <select
            required
            value={form.specialty}
            onChange={(event) => setForm((prev) => ({ ...prev, specialty: event.target.value, doctorId: '', serviceId: '', slotUtc: '' }))}
            className={selectClass}
          >
            <option value="">—</option>
            {specialtyOptions.map((opt) => (
              <option key={opt.key} value={opt.key}>
                {opt.title || t(`doctors.specialties.${opt.key}`)}
              </option>
            ))}
          </select>
        </Field>

        <Field label={t('booking.stepDoctor')}>
          <select
            required
            disabled={!form.specialty}
            value={form.doctorId}
            onChange={(event) => setForm((prev) => ({ ...prev, doctorId: event.target.value, slotUtc: '' }))}
            className={selectClass}
          >
            <option value="">—</option>
            {doctors.map((doctor) => (
              <option key={doctor.id} value={doctor.id}>
                {doctor.fullName}
              </option>
            ))}
          </select>
        </Field>

        <Field label={t('booking.stepService')}>
          <select value={form.serviceId} onChange={set('serviceId')} className={selectClass}>
            <option value="">—</option>
            {services.map((service) => (
              <option key={service.id} value={service.id}>
                {service.name} ({formatNumber(service.price)})
              </option>
            ))}
          </select>
        </Field>

        <div className="flex flex-col gap-1.5">
          <span className="text-sm font-bold text-on-surface">{t('booking.stepDate')}</span>
          <JalaliDateInput
            value={form.jalali}
            ariaLabel={t('booking.date')}
            onChange={(jalali) => setForm((prev) => ({ ...prev, jalali, slotUtc: '' }))}
          />
        </div>

        <div className="flex flex-col gap-2">
          <span className="text-sm font-bold text-on-surface">{t('booking.stepSlot')}</span>
          {!form.doctorId || !gregorianDate ? (
            <p className="rounded-2xl bg-surface-container p-4 text-center text-sm text-on-surface-variant">
              {t('booking.pickSlot')}
            </p>
          ) : availabilityQuery.isLoading ? (
            <p className="rounded-2xl bg-surface-container p-4 text-center text-sm text-on-surface-variant">
              {t('common.loading')}
            </p>
          ) : slots.length === 0 ? (
            <p className="rounded-2xl bg-surface-container p-4 text-center text-sm text-on-surface-variant">
              {t('booking.noSlots')}
            </p>
          ) : (
            <div className="grid grid-cols-3 gap-2">
              {slots.map((slot) => {
                const active = form.slotUtc === slot.startAtUtc;
                return (
                  <button
                    key={slot.startAtUtc}
                    type="button"
                    onClick={() => setForm((prev) => ({ ...prev, slotUtc: slot.startAtUtc }))}
                    className={`flex h-12 items-center justify-center rounded-2xl border text-sm font-bold transition active:scale-95 ${
                      active
                        ? 'border-primary bg-primary text-on-primary'
                        : 'border-outline-variant/40 bg-surface-container-lowest text-on-surface'
                    }`}
                  >
                    {slot.localStart}
                  </button>
                );
              })}
            </div>
          )}
        </div>

        <div className="my-1 h-px bg-outline-variant/30" />

        <Field label={t('booking.stepInfo')}>
          <input
            value={form.fullName}
            onChange={set('fullName')}
            placeholder={t('booking.namePlaceholder')}
            className={selectClass}
          />
        </Field>

        <Field label={t('booking.mobile')}>
          <input
            required
            inputMode="numeric"
            maxLength={11}
            value={form.mobile}
            onChange={set('mobile')}
            placeholder={t('booking.mobilePlaceholder')}
            dir="ltr"
            className={`${selectClass} text-right`}
          />
        </Field>

        {error && (
          <p role="alert" className="rounded-2xl bg-error/10 px-4 py-3 text-sm font-medium text-error">
            {error}
          </p>
        )}

        {/* دکمهٔ چسبان پایین */}
        <div className="fixed inset-x-0 bottom-0 z-40 border-t border-outline-variant/30 bg-surface/95 p-3 pb-[max(0.75rem,env(safe-area-inset-bottom))] backdrop-blur">
          <div className="mx-auto max-w-md">
            <button
              type="submit"
              disabled={onlineBook.isPending}
              className="flex h-12 w-full items-center justify-center gap-2 rounded-2xl bg-primary text-sm font-extrabold text-on-primary shadow-md transition active:scale-[0.98] disabled:opacity-50"
            >
              <span className="material-symbols-outlined text-[20px]">
                {onlineBook.isPending ? 'progress_activity' : 'check_circle'}
              </span>
              {t('booking.confirm')}
            </button>
          </div>
        </div>
      </form>
    </div>
  );
}
