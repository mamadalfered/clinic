import { useEffect, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import {
  gregorianToJalali,
  gregorianToJalaliString,
  isJalaliString,
  jalaliToGregorian,
  normalizeJalali,
  toEnglishDigits,
  toPersianDigits,
} from '@/core/utils/jalali';

/**
 * ورودی تاریخ شمسی با تقویم فارسی.
 *
 * مقدار خروجی همان رشتهٔ `YYYY/MM/DD` (و در حالت `withTime`،
 * `YYYY/MM/DD HH:mm`) است؛ تبدیل به میلادی در سرور انجام می‌شود.
 */
export const JalaliDateInput = ({
  value = '',
  onChange,
  withTime = false,
  placeholder,
  disabled = false,
  className = '',
  ariaLabel,
}) => {
  const { t, i18n } = useTranslation('common');
  const rootRef = useRef(null);
  const [open, setOpen] = useState(false);
  const normalized = normalizeJalali(value);
  const initialDate = useMemo(() => {
    const parsed = jalaliToGregorian(normalized || gregorianToJalaliString(new Date()));
    return parsed ? gregorianToJalali(parsed) : gregorianToJalali(new Date());
  }, [normalized]);
  const [view, setView] = useState(initialDate);
  const [draft, setDraft] = useState(normalized);

  useEffect(() => {
    setDraft(normalized);
    const parsed = jalaliToGregorian(normalized);
    if (parsed) setView(gregorianToJalali(parsed));
  }, [normalized]);

  useEffect(() => {
    if (!open) return undefined;
    const onPointerDown = (event) => {
      if (!rootRef.current?.contains(event.target)) setOpen(false);
    };
    document.addEventListener('mousedown', onPointerDown);
    return () => document.removeEventListener('mousedown', onPointerDown);
  }, [open]);

  const monthLength = useMemo(() => {
    const first = jalaliToGregorian(`${view.jy}/${String(view.jm).padStart(2, '0')}/01`);
    const next = view.jm === 12
      ? jalaliToGregorian(`${view.jy + 1}/01/01`)
      : jalaliToGregorian(`${view.jy}/${String(view.jm + 1).padStart(2, '0')}/01`);
    if (!first || !next) return 30;
    return Math.round((next.getTime() - first.getTime()) / 86_400_000);
  }, [view]);

  const firstWeekday = useMemo(() => {
    const first = jalaliToGregorian(`${view.jy}/${String(view.jm).padStart(2, '0')}/01`);
    if (!first) return 0;
    return (first.getUTCDay() + 1) % 7;
  }, [view]);

  const monthLabel = useMemo(() => {
    const first = jalaliToGregorian(`${view.jy}/${String(view.jm).padStart(2, '0')}/01`);
    if (!first) return `${view.jy}/${view.jm}`;
    return new Intl.DateTimeFormat('fa-IR-u-ca-persian', {
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC',
    }).format(first);
  }, [view]);

  const digits = (number) => (i18n.language === 'fa' ? toPersianDigits(number) : String(number));
  const weekdays = Array.from({ length: 7 }, (_, index) => t(`ui.jalaliDate.weekday${index}`));

  const changeMonth = (delta) => {
    let month = view.jm + delta;
    let year = view.jy;
    if (month < 1) { month = 12; year -= 1; }
    if (month > 12) { month = 1; year += 1; }
    setView({ jy: year, jm: month, jd: 1 });
  };

  const commit = (datePart) => {
    const timePart = withTime ? (draft.split(' ')[1] ?? '00:00') : '';
    onChange?.(withTime ? `${datePart} ${timePart}` : datePart);
    setDraft(withTime ? `${datePart} ${timePart}` : datePart);
    setOpen(false);
  };

  const selectDay = (day) => {
    const datePart = `${view.jy}/${String(view.jm).padStart(2, '0')}/${String(day).padStart(2, '0')}`;
    commit(datePart);
  };

  const handleTyping = (event) => {
    const next = toEnglishDigits(event.target.value);
    setDraft(next);
    if (isJalaliString(next)) {
      const normalizedValue = normalizeJalali(next);
      const parsed = jalaliToGregorian(normalizedValue);
      if (parsed) setView(gregorianToJalali(parsed));
      onChange?.(normalizedValue);
    }
  };

  const shownValue = i18n.language === 'fa' ? toPersianDigits(draft) : draft;
  const dayCells = Array.from({ length: firstWeekday }, () => null)
    .concat(Array.from({ length: monthLength }, (_, index) => index + 1));

  return (
    <div ref={rootRef} className={`relative ${className}`}>
      <div className={`flex h-11 items-center gap-1 rounded-xl border border-outline-variant/40 bg-surface-container-low px-2 focus-within:border-primary/50 ${disabled ? 'opacity-60' : ''}`}>
        <input
          value={shownValue}
          onChange={handleTyping}
          placeholder={placeholder ?? t('ui.jalaliDate.placeholder')}
          disabled={disabled}
          dir="ltr"
          aria-label={ariaLabel}
          className="min-w-0 flex-1 bg-transparent text-body-sm outline-none"
        />
        <button
          type="button"
          disabled={disabled}
          onClick={() => setOpen((current) => !current)}
          className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg text-primary hover:bg-primary/10"
          aria-label={t('ui.jalaliDate.open')}
        >
          <span className="material-symbols-outlined text-[20px]">calendar_month</span>
        </button>
        {draft && (
          <button
            type="button"
            disabled={disabled}
            onClick={() => { onChange?.(''); setDraft(''); }}
            className="flex h-7 w-7 shrink-0 items-center justify-center rounded-lg text-outline hover:bg-error/10 hover:text-error"
            aria-label={t('ui.jalaliDate.clear')}
          >
            <span className="material-symbols-outlined text-[16px]">close</span>
          </button>
        )}
      </div>

      {withTime && (
        <input
          type="time"
          value={draft.split(' ')[1] ?? '00:00'}
          disabled={disabled}
          onChange={(event) => {
            const datePart = draft.split(' ')[0] || normalizeJalali(gregorianToJalaliString(new Date()));
            onChange?.(`${datePart} ${event.target.value}`);
            setDraft(`${datePart} ${event.target.value}`);
          }}
          className="mt-1 h-9 w-full rounded-lg border border-outline-variant/40 bg-surface-container-low px-2 text-label-sm"
          aria-label={t('ui.jalaliDate.time')}
        />
      )}

      {open && (
        <div className="absolute z-50 mt-1 w-72 rounded-2xl border border-outline-variant/30 bg-surface-container-lowest p-3 shadow-xl">
          <div className="mb-2 flex items-center justify-between">
            <button type="button" onClick={() => changeMonth(-1)} className="flex h-8 w-8 items-center justify-center rounded-lg text-primary hover:bg-primary/10" aria-label={t('ui.jalaliDate.previousMonth')}>
              <span className="material-symbols-outlined text-[18px]">chevron_right</span>
            </button>
            <span className="text-label-md font-bold text-on-surface">{monthLabel}</span>
            <button type="button" onClick={() => changeMonth(1)} className="flex h-8 w-8 items-center justify-center rounded-lg text-primary hover:bg-primary/10" aria-label={t('ui.jalaliDate.nextMonth')}>
              <span className="material-symbols-outlined text-[18px]">chevron_left</span>
            </button>
          </div>
          <div className="mb-1 grid grid-cols-7 gap-1 text-center text-label-sm text-outline">
            {(Array.isArray(weekdays) ? weekdays : ['ش', 'ی', 'د', 'س', 'چ', 'پ', 'ج']).map((day) => <span key={day}>{day}</span>)}
          </div>
          <div className="grid grid-cols-7 gap-1">
            {dayCells.map((day, index) => day ? (
              <button
                key={`${view.jy}-${view.jm}-${day}`}
                type="button"
                onClick={() => selectDay(day)}
                className={`flex h-8 items-center justify-center rounded-lg text-label-sm transition ${
                  Number(normalized.split(' ')[0].split('/')[2]) === day
                    ? 'bg-primary font-bold text-primary-fg'
                    : 'text-on-surface hover:bg-primary/10'
                }`}
              >
                {digits(day)}
              </button>
            ) : <span key={`empty-${index}`} />)}
          </div>
          <div className="mt-2 flex items-center justify-between border-t border-outline-variant/20 pt-2">
            <select
              value={view.jm}
              onChange={(event) => setView({ ...view, jm: Number(event.target.value) })}
              className="h-8 rounded-lg border border-outline-variant/40 bg-surface-container-low px-1 text-label-sm"
            >
              {Array.from({ length: 12 }, (_, index) => index + 1).map((month) => (
                <option key={month} value={month}>{digits(month)}</option>
              ))}
            </select>
            <select
              value={view.jy}
              onChange={(event) => setView({ ...view, jy: Number(event.target.value) })}
              className="h-8 rounded-lg border border-outline-variant/40 bg-surface-container-low px-1 text-label-sm"
            >
              {Array.from({ length: 100 }, (_, index) => view.jy - 70 + index).map((year) => (
                <option key={year} value={year}>{digits(year)}</option>
              ))}
            </select>
            <button type="button" onClick={() => commit(normalizeJalali(gregorianToJalaliString(new Date())))} className="h-8 rounded-lg bg-primary/10 px-2 text-label-sm font-bold text-primary">
              {t('ui.jalaliDate.today')}
            </button>
          </div>
        </div>
      )}
    </div>
  );
};
