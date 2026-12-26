/* پنل برنامهٔ حضور پزشک: بازه‌های هفتگی (با ظرفیت/انتشار/اعتبار شمسی) و
   استثناهای یک‌روزه (مرخصی/تعطیلی/شیفت اضافه). */
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { jalaliToGregorian } from '@/core/utils/jalali';
import { JalaliDateInput } from '@/shared/ui/JalaliDateInput';
import {
  useAddScheduleException,
  useDoctorSchedule,
  useRemoveScheduleException,
  useScheduleExceptions,
  useSetSchedule,
} from '../hooks/useCare';

const DAY_OPTIONS = [0, 1, 2, 3, 4, 5, 6];
const DAY_NAMES = ['شنبه', 'یکشنبه', 'دوشنبه', 'سه‌شنبه', 'چهارشنبه', 'پنجشنبه', 'جمعه'];
const blankSlot = () => ({
  dayOfWeek: 0, startTime: '09:00', endTime: '13:00', slotMinutes: 15,
  capacityPerSlot: 1, isPublished: true, validFrom: '', validTo: '',
});
const blankException = () => ({ dateJalali: '', type: 'leave', startTime: '', endTime: '', reason: '' });

const toGregorian = (jalali) => {
  const parsed = jalaliToGregorian(jalali);
  return parsed ? parsed.toISOString().slice(0, 10) : '';
};

export const DoctorSchedulePanel = ({ doctorId, canWrite }) => {
  const { t } = useTranslation('care');
  const [slots, setSlots] = useState([blankSlot]);
  const [exc, setExc] = useState(blankException);
  const [error, setError] = useState('');

  const scheduleQuery = useDoctorSchedule(doctorId);
  const setSchedule = useSetSchedule();
  const exceptionsQuery = useScheduleExceptions(doctorId);
  const addException = useAddScheduleException(doctorId);
  const removeException = useRemoveScheduleException(doctorId);

  useEffect(() => {
    if (!doctorId || !scheduleQuery.data) return;
    const loaded = scheduleQuery.data.map((slot) => ({
      dayOfWeek: slot.dayOfWeek,
      startTime: slot.startTime,
      endTime: slot.endTime,
      slotMinutes: slot.slotMinutes,
      capacityPerSlot: slot.capacityPerSlot ?? 1,
      isPublished: slot.isPublished ?? true,
      validFrom: slot.validFrom ?? '',
      validTo: slot.validTo ?? '',
    }));
    setSlots(loaded.length ? loaded : [blankSlot()]);
  }, [doctorId, scheduleQuery.data]);

  const exceptions = exceptionsQuery.data ?? [];

  const updateSlot = (index, key, value) =>
    setSlots((prev) => prev.map((slot, i) => (i === index ? { ...slot, [key]: value } : slot)));

  const submitSchedule = async (event) => {
    event.preventDefault();
    setError('');
    if (!doctorId) return setError(t('schedule.pickDoctor'));
    try {
      await setSchedule.mutateAsync({
        doctorId,
        slots: slots.map((slot) => ({
          dayOfWeek: Number(slot.dayOfWeek),
          startTime: slot.startTime,
          endTime: slot.endTime,
          slotMinutes: Number(slot.slotMinutes) || 15,
          capacityPerSlot: Number(slot.capacityPerSlot) || 1,
          isPublished: slot.isPublished,
          validFrom: toGregorian(slot.validFrom) || null,
          validTo: toGregorian(slot.validTo) || null,
        })),
      });
    } catch {
      /* پیام سرور در toast است. */
    }
  };

  const submitException = async (event) => {
    event.preventDefault();
    const date = toGregorian(exc.dateJalali);
    if (!date) return;
    await addException.mutateAsync({
      date,
      type: exc.type,
      startTime: exc.startTime || null,
      endTime: exc.endTime || null,
      reason: exc.reason.trim() || null,
    });
    setExc(blankException());
  };

  return (
    <div className="flex flex-col gap-4">
      <section className="rounded-2xl bg-surface-container p-4">
        <h2 className="mb-2 text-sm font-bold">{t('schedule.title')}</h2>
        {!doctorId ? (
          <p className="text-sm text-on-surface-variant">{t('schedule.pickDoctor')}</p>
        ) : (
          <form onSubmit={submitSchedule} className="flex flex-col gap-3">
            <p className="text-xs text-on-surface-variant">{t('schedule.hint')}</p>
            {slots.map((slot, index) => (
              <div key={index} className="flex flex-col gap-2 rounded-xl bg-surface p-3">
                <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
                  <select value={slot.dayOfWeek} onChange={(e) => updateSlot(index, 'dayOfWeek', Number(e.target.value))} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1 text-sm">
                    {DAY_OPTIONS.map((d) => <option key={d} value={d}>{DAY_NAMES[d]}</option>)}
                  </select>
                  <input type="time" value={slot.startTime} onChange={(e) => updateSlot(index, 'startTime', e.target.value)} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1 text-sm" />
                  <input type="time" value={slot.endTime} onChange={(e) => updateSlot(index, 'endTime', e.target.value)} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1 text-sm" />
                  <input type="number" min="5" max="120" value={slot.slotMinutes} onChange={(e) => updateSlot(index, 'slotMinutes', e.target.value)} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1 text-sm" />
                </div>
                <div className="grid grid-cols-2 items-end gap-2 sm:grid-cols-4">
                  <label className="flex flex-col gap-1 text-xs">
                    <span>{t('schedule.capacity')}</span>
                    <input type="number" min="1" max="20" value={slot.capacityPerSlot} onChange={(e) => updateSlot(index, 'capacityPerSlot', e.target.value)} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1" />
                  </label>
                  <label className="flex items-center gap-2 text-xs">
                    <input type="checkbox" checked={slot.isPublished} onChange={(e) => updateSlot(index, 'isPublished', e.target.checked)} />
                    {t('schedule.published')}
                  </label>
                  <label className="flex flex-col gap-1 text-xs">
                    <span>{t('schedule.validFrom')}</span>
                    <JalaliDateInput value={slot.validFrom} onChange={(v) => updateSlot(index, 'validFrom', v)} />
                  </label>
                  <label className="flex flex-col gap-1 text-xs">
                    <span>{t('schedule.validTo')}</span>
                    <JalaliDateInput value={slot.validTo} onChange={(v) => updateSlot(index, 'validTo', v)} />
                  </label>
                </div>
              </div>
            ))}
            {error && <p className="text-sm text-error">{error}</p>}
            <div className="flex flex-wrap gap-2">
              <button type="button" onClick={() => setSlots((prev) => [...prev, blankSlot()])} className="rounded-xl bg-surface px-4 py-2 text-sm">{t('schedule.addSlot')}</button>
              {canWrite && <button type="submit" disabled={setSchedule.isPending} className="rounded-xl bg-primary px-4 py-2 text-sm font-bold text-on-primary disabled:opacity-50">{t('common.save')}</button>}
            </div>
          </form>
        )}
      </section>

      {doctorId && (
        <section className="rounded-2xl bg-surface-container p-4">
          <h2 className="mb-2 text-sm font-bold">{t('schedule.exceptionsTitle')}</h2>
          {exceptions.length === 0 && <p className="text-sm text-on-surface-variant">{t('schedule.noExceptions')}</p>}
          <ul className="mb-3 flex flex-col gap-1">
            {exceptions.map((item) => (
              <li key={item.id} className="flex items-center justify-between rounded-lg bg-surface px-3 py-2 text-sm">
                <span>{item.date} · {t(`schedule.exceptionTypes.${item.type}`)}{item.reason ? ` · ${item.reason}` : ''}</span>
                {canWrite && <button type="button" onClick={() => removeException.mutateAsync(item.id)} className="text-xs text-error">{t('common.delete')}</button>}
              </li>
            ))}
          </ul>
          {canWrite && (
            <form onSubmit={submitException} className="grid grid-cols-2 gap-2 rounded-xl bg-surface p-3 sm:grid-cols-4">
              <JalaliDateInput value={exc.dateJalali} onChange={(v) => setExc((p) => ({ ...p, dateJalali: v }))} />
              <select value={exc.type} onChange={(e) => setExc((p) => ({ ...p, type: e.target.value }))} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1 text-sm">
                <option value="leave">{t('schedule.exceptionTypes.leave')}</option>
                <option value="holiday">{t('schedule.exceptionTypes.holiday')}</option>
                <option value="extra">{t('schedule.exceptionTypes.extra')}</option>
              </select>
              {exc.type === 'extra' && (
                <>
                  <input type="time" value={exc.startTime} onChange={(e) => setExc((p) => ({ ...p, startTime: e.target.value }))} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1 text-sm" />
                  <input type="time" value={exc.endTime} onChange={(e) => setExc((p) => ({ ...p, endTime: e.target.value }))} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1 text-sm" />
                </>
              )}
              <input value={exc.reason} onChange={(e) => setExc((p) => ({ ...p, reason: e.target.value }))} placeholder={t('schedule.reason')} className="col-span-2 rounded-lg border border-outline bg-surface-container-lowest px-2 py-1 text-sm" />
              <button type="submit" disabled={addException.isPending} className="rounded-lg bg-primary px-3 py-1.5 text-sm font-bold text-on-primary disabled:opacity-50">{t('schedule.addException')}</button>
            </form>
          )}
        </section>
      )}
    </div>
  );
}
