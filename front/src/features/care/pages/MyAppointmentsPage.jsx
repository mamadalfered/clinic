/* پنل بیمار — مسیر: /me. نوبت‌های خودِ کاربرِ واردشده (بر اساس موبایل). */
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/core/auth/useAuth';
import { formatJalaliDateTime } from '@/core/utils/date';
import { formatNumber } from '@/core/utils/persianNumber';
import { useMyAppointments } from '../hooks/useCare';

export default function MyAppointmentsPage() {
  const { t } = useTranslation('care');
  const { isAuthenticated } = useAuth();
  const query = useMyAppointments();
  const items = Array.isArray(query.data) ? query.data : [];

  if (!isAuthenticated) {
    return (
      <div className="mx-auto flex min-h-dvh max-w-md flex-col items-center justify-center gap-4 px-5 text-center">
        <span className="flex h-16 w-16 items-center justify-center rounded-2xl bg-primary/10">
          <span className="material-symbols-outlined text-[32px] text-primary">badge</span>
        </span>
        <p className="text-sm text-on-surface-variant">{t('me.loginFirst')}</p>
        <Link
          to="/login"
          className="flex h-12 items-center justify-center rounded-2xl bg-primary px-6 text-sm font-extrabold text-on-primary active:scale-[0.98]"
        >
          {t('home.patientLogin')}
        </Link>
      </div>
    );
  }

  return (
    <div className="mx-auto flex w-full max-w-md flex-col gap-4 px-4 pb-10 pt-6">
      <header>
        <h1 className="text-xl font-extrabold text-on-surface">{t('me.greeting')}</h1>
        <p className="mt-0.5 text-sm text-on-surface-variant">{t('me.intro')}</p>
      </header>

      <Link
        to="/book"
        className="flex h-12 items-center justify-center gap-2 rounded-2xl bg-primary text-sm font-extrabold text-on-primary shadow-sm active:scale-[0.98]"
      >
        <span className="material-symbols-outlined text-[20px]">add</span>
        {t('me.newAppointment')}
      </Link>

      {query.isLoading && <p className="py-6 text-center text-sm text-on-surface-variant">{t('common.loading')}</p>}

      {!query.isLoading && items.length === 0 && (
        <div className="flex flex-col items-center gap-2 rounded-3xl bg-surface-container-lowest p-8 text-center shadow-sm">
          <span className="material-symbols-outlined text-[40px] text-outline">event_busy</span>
          <p className="text-sm font-bold text-on-surface">{t('me.emptyTitle')}</p>
          <p className="text-xs text-on-surface-variant">{t('me.emptyBody')}</p>
        </div>
      )}

      {items.map((item) => (
        <article key={item.id} className="rounded-2xl bg-surface-container-lowest p-4 shadow-sm">
          <div className="flex items-start justify-between gap-2">
            <div>
              <p className="font-bold text-on-surface">{item.doctorName}</p>
              <p className="mt-0.5 text-sm text-on-surface-variant">
                {item.doctorSpecialty}
                {item.serviceName ? ` · ${item.serviceName}` : ''}
              </p>
            </div>
            <span className="shrink-0 rounded-full bg-primary/10 px-3 py-1 text-xs font-bold text-primary">
              {t(`appointments.statusLabels.${item.status}`)}
            </span>
          </div>
          <div className="mt-3 flex items-center justify-between border-t border-outline-variant/30 pt-3 text-sm">
            <span className="flex items-center gap-1 text-on-surface-variant">
              <span className="material-symbols-outlined text-[18px]">schedule</span>
              {formatJalaliDateTime(item.startAtUtc)}
            </span>
            <span className="font-bold text-on-surface">
              {t('me.fee')}: {formatNumber(item.fee)}
            </span>
          </div>
        </article>
      ))}
    </div>
  );
}
