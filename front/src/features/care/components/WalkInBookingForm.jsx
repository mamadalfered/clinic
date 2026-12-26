/* فرم ثبت نوبت حضوری (walk-in) برای صفحهٔ نوبت‌ها.
   وضعیت فرم، انتخاب اسلات و ثبت را خودش نگه می‌دارد؛ پزشک/خدمت را از props
   می‌گیرد. مجوز نوشتن در والد بررسی و این کامپوننت فقط رندر می‌شود. */
import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { jalaliToGregorian } from '@/core/utils/jalali';
import { JalaliDateInput } from '@/shared/ui/JalaliDateInput';
import { Card, CardHeader, CardBody } from '@/shared/ui/Card';
import { Button } from '@/shared/ui/Button';
import { Field } from '@/shared/ui/Field';
import { Input, Select } from '@/shared/ui/Input';
import { useBookAppointment, useDoctorSlots, useSpecialtyOptions } from '../hooks/useCare';
import { useSlotsLive } from '../hooks/useSlotsLive';

const blankForm = () => ({
  specialty: '',
  doctorId: '',
  serviceId: '',
  patientFullName: '',
  patientMobile: '',
  visitJalali: '',
  slotUtc: '',
});

export const WalkInBookingForm = ({ doctors = [], services = [] }) => {
  const { t } = useTranslation('care');
  const specialtyOptions = useSpecialtyOptions();
  const [form, setForm] = useState(blankForm);
  const [error, setError] = useState('');
  const bookAppointment = useBookAppointment();

  const gregorianDate = useMemo(() => {
    const parsed = jalaliToGregorian(form.visitJalali);
    return parsed ? parsed.toISOString().slice(0, 10) : '';
  }, [form.visitJalali]);

  const specialtyDoctors = useMemo(
    () => (form.specialty ? doctors.filter((d) => d.specialty === form.specialty) : doctors),
    [doctors, form.specialty],
  );
  const specialtyServices = useMemo(
    () => (form.specialty ? services.filter((s) => !s.specialty || s.specialty === form.specialty) : services),
    [services, form.specialty],
  );

  const slotsQuery = useDoctorSlots(form.doctorId, gregorianDate);
  useSlotsLive(form.doctorId);
  const slots = Array.isArray(slotsQuery.data?.slots) ? slotsQuery.data.slots : [];

  const set = (key) => (event) => setForm((prev) => ({ ...prev, [key]: event.target.value }));
  const setAndResetSlot = (key) => (event) =>
    setForm((prev) => ({ ...prev, [key]: event.target.value, slotUtc: '' }));

  const submit = async (event) => {
    event.preventDefault();
    setError('');

    if (!form.specialty) return setError(t('booking.pickSpecialty'));
    if (!form.doctorId) return setError(t('appointments.doctor'));
    if (form.patientMobile.trim().length !== 11) return setError(t('appointments.patientMobile'));
    if (!form.visitJalali) return setError(t('appointments.date'));
    if (!form.slotUtc) return setError(t('appointments.pickSlot'));

    try {
      await bookAppointment.mutateAsync({
        doctorId: form.doctorId,
        patientFullName: form.patientFullName.trim(),
        patientMobile: form.patientMobile.trim(),
        serviceId: form.serviceId || null,
        startAtUtc: form.slotUtc,
        source: 'walkIn',
      });
      setForm(blankForm());
    } catch {
      /* پیام سرور در toast است. */
    }
  };

  return (
    <Card>
      <CardHeader title={t('appointments.book')} description={t('appointments.bookHint')} />
      <CardBody>
        <form onSubmit={submit} className="flex flex-col gap-3.5">
          <Field label={t('appointments.specialty')} htmlFor="ap-specialty" required>
            <Select
              id="ap-specialty"
              required
              value={form.specialty}
              onChange={(event) => setForm((prev) => ({ ...prev, specialty: event.target.value, doctorId: '', serviceId: '', slotUtc: '' }))}
            >
              <option value="">—</option>
              {specialtyOptions.map((opt) => (
                <option key={opt.key} value={opt.key}>{opt.title || t(`doctors.specialties.${opt.key}`)}</option>
              ))}
            </Select>
          </Field>

          <Field label={t('appointments.doctor')} htmlFor="ap-doctor" required>
            <Select id="ap-doctor" required disabled={!form.specialty} value={form.doctorId} onChange={setAndResetSlot('doctorId')}>
              <option value="">—</option>
              {specialtyDoctors.map((doctor) => (
                <option key={doctor.id} value={doctor.id}>{doctor.fullName}</option>
              ))}
            </Select>
          </Field>

          <Field label={t('appointments.service')} htmlFor="ap-service">
            <Select id="ap-service" value={form.serviceId} onChange={set('serviceId')}>
              <option value="">—</option>
              {specialtyServices.map((service) => (
                <option key={service.id} value={service.id}>{service.name}</option>
              ))}
            </Select>
          </Field>

          <div className="grid grid-cols-2 gap-3">
            <Field label={t('appointments.patientName')} htmlFor="ap-name">
              <Input id="ap-name" value={form.patientFullName} onChange={set('patientFullName')} />
            </Field>
            <Field label={t('appointments.patientMobile')} htmlFor="ap-mobile" required>
              <Input id="ap-mobile" required inputMode="numeric" maxLength={11} value={form.patientMobile} onChange={set('patientMobile')} dir="ltr" />
            </Field>
          </div>

          <Field label={t('appointments.date')} htmlFor="ap-date">
            <JalaliDateInput
              value={form.visitJalali}
              ariaLabel={t('appointments.date')}
              onChange={(jalali) => setForm((prev) => ({ ...prev, visitJalali: jalali, slotUtc: '' }))}
            />
          </Field>

          <div className="flex flex-col gap-2">
            <span className="text-xs font-medium text-fg">{t('appointments.slots')}</span>
            {!form.doctorId || !gregorianDate ? (
              <p className="rounded-lg bg-surface-2 px-3 py-2 text-xs text-fg-muted">{t('appointments.pickSlot')}</p>
            ) : slotsQuery.isLoading ? (
              <p className="rounded-lg bg-surface-2 px-3 py-2 text-xs text-fg-muted">{t('common.loading')}</p>
            ) : slots.length === 0 ? (
              <p className="rounded-lg bg-surface-2 px-3 py-2 text-xs text-fg-muted">{t('appointments.noSlots')}</p>
            ) : (
              <div className="flex flex-wrap gap-2">
                {slots.map((slot) => {
                  const active = form.slotUtc === slot.startAtUtc;
                  return (
                    <button
                      key={slot.startAtUtc}
                      type="button"
                      onClick={() => setForm((prev) => ({ ...prev, slotUtc: slot.startAtUtc }))}
                      className={`h-9 rounded-lg border px-3 text-sm font-bold tabular-nums transition ${
                        active ? 'border-primary bg-primary text-on-primary' : 'border-border-strong bg-surface text-fg hover:border-primary/50'
                      }`}
                    >
                      {slot.localStart}
                    </button>
                  );
                })}
              </div>
            )}
          </div>

          {error && <p role="alert" className="text-xs font-medium text-danger">{error}</p>}

          <Button type="submit" loading={bookAppointment.isPending} className="w-full">
            {t('appointments.book')}
          </Button>
        </form>
      </CardBody>
    </Card>
  );
};
