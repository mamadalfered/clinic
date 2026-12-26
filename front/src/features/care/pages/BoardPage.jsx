/* نمایشگر سالن (عمومی) — مسیر: /board.
   شمارهٔ در حال ویزیت و شماره‌های در انتظار هر پزشک، بدون دادهٔ شخصی. */
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { formatNumber } from '@/core/utils/persianNumber';
import { usePublicDoctors, useQueueBoard } from '../hooks/useCare';

export default function BoardPage() {
  const { t } = useTranslation('care');
  const doctorsQuery = usePublicDoctors();
  const doctors = doctorsQuery.data ?? [];
  const [doctorId, setDoctorId] = useState('');

  useEffect(() => {
    if (!doctorId && doctors.length > 0) setDoctorId(doctors[0].id);
  }, [doctors, doctorId]);

  const boardQuery = useQueueBoard(doctorId);
  const board = boardQuery.data;

  return (
    <div className="mx-auto flex max-w-3xl flex-col gap-4 px-4 py-8">
      <header className="flex flex-wrap items-end justify-between gap-3">
        <h1 className="text-lg font-bold text-on-surface">{t('board.title')}</h1>
        <select value={doctorId} onChange={(e) => setDoctorId(e.target.value)} className="rounded-xl border border-outline bg-surface-container-lowest px-3 py-2 text-sm">
          {doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
        </select>
      </header>

      <section className="rounded-3xl bg-surface-container p-6 text-center">
        <p className="text-sm text-on-surface-variant">{t('board.now')}</p>
        <p className="mt-2 text-7xl font-bold text-primary">{board?.currentNumber != null ? formatNumber(board.currentNumber) : '—'}</p>
      </section>

      <section className="rounded-2xl bg-surface-container p-4">
        <h2 className="mb-3 text-sm font-bold">{t('board.waiting')}</h2>
        {!board || board.waitingNumbers.length === 0 ? (
          <p className="text-sm text-on-surface-variant">{t('board.empty')}</p>
        ) : (
          <div className="flex flex-wrap gap-3">
            {board.waitingNumbers.map((n) => (
              <span key={n} className="rounded-xl bg-surface-container-lowest px-4 py-2 text-2xl font-bold text-on-surface shadow-sm">
                {formatNumber(n)}
              </span>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
