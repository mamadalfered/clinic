/* دیالوگ تغییر زمان نوبت: تاریخ شمسی ← اسلات آزاد (همان منطق فرم حضوری). */
import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { jalaliToGregorian, normalizeJalali } from '@/core/utils/jalali';
import { Modal } from '@/shared/ui/Modal';
import { Button } from '@/shared/ui/Button';
import { Field } from '@/shared/ui/Field';
import { JalaliDateInput } from '@/shared/ui/JalaliDateInput';
import { cn } from '@/core/utils/cn';
import { useDoctorSlots, useRescheduleAppointment } from '../hooks/useCare';

export const RescheduleDialog = ({ appointment, onClose }) => {
  const { t } = useTranslation('care');
  const reschedule = useRescheduleAppointment();
  // visitDate از API رشتهٔ شمسی است؛ فقط نرمال‌سازی (نه دوباره‌تبدیل میلادی→شمسی).
  const [jalali, setJalali] = useState(
    appointment?.visitDate ? normalizeJalali(String(appointment.visitDate).split(' ')[0]) : '',
  );

  const gregorianDate = useMemo(() => {
    const parsed = jalaliToGregorian(jalali);
    return parsed ? parsed.toISOString().slice(0, 10) : '';
  }, [jalali]);

  const slotsQuery = useDoctorSlots(appointment?.doctorId, gregorianDate);
  const slots = Array.isArray(slotsQuery.data?.slots) ? slotsQuery.data.slots : [];
  const [slotUtc, setSlotUtc] = useState('');

  const submit = () => {
    if (!slotUtc || !appointment) return;
    reschedule.mutate(
      { id: appointment.id, startAtUtc: slotUtc },
      { onSuccess: () => onClose() },
    );
  };

  return (
    <Modal open={Boolean(appointment)} onClose={onClose} title={t('appointments.rescheduleTitle')}>
      <div className="flex flex-col gap-3">
        <Field label={t('appointments.date')}>
          <JalaliDateInput value={jalali} onChange={(v) => { setJalali(v); setSlotUtc(''); }} />
        </Field>

        {gregorianDate && (
          <div className="flex flex-col gap-2">
            <p className="text-xs text-fg-muted">{slotsQuery.isLoading ? t('common.loading') : t('appointments.freeSlots')}</p>
            {!slotsQuery.isLoading && slots.length === 0 && (
              <p className="text-xs text-fg-subtle">{t('appointments.noSlots')}</p>
            )}
            <div className="flex flex-wrap gap-2">
              {slots.map((slot) => (
                <button
                  key={slot.startAtUtc}
                  type="button"
                  onClick={() => setSlotUtc(slot.startAtUtc)}
                  className={cn(
                    'rounded-lg border px-3 py-1.5 text-sm tabular-nums transition-colors',
                    slotUtc === slot.startAtUtc ? 'border-primary bg-primary text-on-primary' : 'border-outline bg-surface-container-lowest text-fg hover:bg-surface-2',
                  )}
                >
                  {slot.localStart || new Date(slot.startAtUtc).toLocaleTimeString('fa-IR', { hour: '2-digit', minute: '2-digit' })}
                </button>
              ))}
            </div>
          </div>
        )}

        <div className="mt-2 flex justify-end gap-2">
          <Button variant="ghost" onClick={onClose}>{t('common.cancel')}</Button>
          <Button onClick={submit} disabled={!slotUtc || reschedule.isPending}>{t('appointments.reschedule')}</Button>
        </div>
      </div>
    </Modal>
  );
};
