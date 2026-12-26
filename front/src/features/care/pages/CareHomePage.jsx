/* خانهٔ بیمار (عمومی) — مسیر: /home.
   ورودی اصلی مراجع: معرفی، راهنمای رزرو، تخصص‌ها و دسترسی به پنل پرسنل. */
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { PERMISSIONS } from '@/core/access/permissions';
import { usePermission } from '@/core/auth/useAuth';

const STEPS = ['pick', 'time', 'confirm'];
const PERKS = [
  { key: 'fast', icon: 'schedule' },
  { key: 'reminder', icon: 'event_available' },
  { key: 'secure', icon: 'shield_lock' },
];
const SPECIALTIES = [
  { key: 'dental', icon: 'dentistry' },
  { key: 'obgyn', icon: 'pregnant_woman' },
  { key: 'general', icon: 'stethoscope' },
  { key: 'sonography', icon: 'monitor_heart' },
];

export default function CareHomePage() {
  const { t } = useTranslation('care');
  const canStaff = usePermission(PERMISSIONS.CARE_READ);

  return (
    <div className="mx-auto flex w-full max-w-3xl flex-col gap-6 px-4 pb-28 pt-6 sm:pb-10">
      {/* قهرمان */}
      <section className="relative overflow-hidden rounded-3xl bg-gradient-to-br from-primary to-primary-hover p-6 text-on-primary shadow-lg sm:p-8">
        <span className="inline-flex items-center gap-1.5 rounded-full bg-white/15 px-3 py-1 text-xs font-bold">
          <span className="material-symbols-outlined text-[16px]">bolt</span>
          {t('home.heroBadge')}
        </span>
        <h1 className="mt-3 text-2xl font-extrabold leading-tight sm:text-3xl">
          {t('home.heroTitle')}
        </h1>
        <p className="mt-2 max-w-md text-sm leading-relaxed text-on-primary/85">
          {t('home.heroSubtitle')}
        </p>
        <div className="mt-5 flex flex-col gap-2 sm:flex-row">
          <Link
            to="/book"
            className="flex h-12 items-center justify-center gap-2 rounded-2xl bg-white px-5 text-sm font-extrabold text-primary shadow-sm transition active:scale-[0.98]"
          >
            <span className="material-symbols-outlined text-[20px]">event_available</span>
            {t('home.bookNow')}
          </Link>
          <Link
            to="/me"
            className="flex h-12 items-center justify-center gap-2 rounded-2xl border border-white/40 px-5 text-sm font-bold text-on-primary transition active:scale-[0.98]"
          >
            <span className="material-symbols-outlined text-[20px]">list_alt</span>
            {t('home.track')}
          </Link>
        </div>
      </section>

      {/* چطور کار می‌کند */}
      <section>
        <h2 className="mb-3 text-base font-bold text-on-surface">{t('home.howTitle')}</h2>
        <div className="-mx-4 flex snap-x gap-3 overflow-x-auto px-4 pb-1 sm:mx-0 sm:grid sm:grid-cols-3 sm:overflow-visible sm:px-0">
          {STEPS.map((key, index) => (
            <div
              key={key}
              className="w-64 shrink-0 snap-start rounded-2xl bg-surface-container-lowest p-4 shadow-sm sm:w-auto"
            >
              <div className="flex items-center gap-2">
                <span className="flex h-7 w-7 items-center justify-center rounded-full bg-primary/10 text-sm font-extrabold text-primary">
                  {index + 1}
                </span>
                <h3 className="text-sm font-bold text-on-surface">{t(`home.steps.${key}.title`)}</h3>
              </div>
              <p className="mt-2 text-xs leading-relaxed text-on-surface-variant">
                {t(`home.steps.${key}.body`)}
              </p>
            </div>
          ))}
        </div>
      </section>

      {/* تخصص‌ها */}
      <section>
        <h2 className="mb-3 text-base font-bold text-on-surface">{t('home.specialties')}</h2>
        <div className="grid grid-cols-2 gap-3">
          {SPECIALTIES.map((item) => (
            <Link
              key={item.key}
              to="/book"
              className="flex flex-col gap-2 rounded-2xl bg-surface-container-lowest p-4 shadow-sm transition active:scale-[0.98] hover:shadow-md"
            >
              <span className="flex h-11 w-11 items-center justify-center rounded-xl bg-primary/10 text-primary">
                <span className="material-symbols-outlined text-[24px]">{item.icon}</span>
              </span>
              <h3 className="text-sm font-bold text-on-surface">{t(`home.items.${item.key}.title`)}</h3>
              <p className="text-xs leading-relaxed text-on-surface-variant">
                {t(`home.items.${item.key}.body`)}
              </p>
            </Link>
          ))}
        </div>
      </section>

      {/* چرا این‌جا */}
      <section>
        <h2 className="mb-3 text-base font-bold text-on-surface">{t('home.whyTitle')}</h2>
        <div className="grid gap-3 sm:grid-cols-3">
          {PERKS.map((item) => (
            <div key={item.key} className="flex items-start gap-3 rounded-2xl bg-surface-container p-4">
              <span className="material-symbols-outlined text-[24px] text-primary">
                {item.icon}
              </span>
              <div>
                <h3 className="text-sm font-bold text-on-surface">{t(`home.perks.${item.key}.title`)}</h3>
                <p className="mt-0.5 text-xs leading-relaxed text-on-surface-variant">
                  {t(`home.perks.${item.key}.body`)}
                </p>
              </div>
            </div>
          ))}
        </div>
      </section>

      {/* اطلاعات کلینیک */}
      <section className="rounded-2xl bg-surface-container-lowest p-4 shadow-sm">
        <h2 className="mb-2 text-base font-bold text-on-surface">{t('home.infoTitle')}</h2>
        <dl className="flex flex-col gap-2 text-sm">
          <div className="flex items-center gap-2 text-on-surface-variant">
            <span className="material-symbols-outlined text-[18px] text-primary">schedule</span>
            <dt className="font-bold text-on-surface">{t('home.hoursLabel')}</dt>
            <dd>{t('home.hoursValue')}</dd>
          </div>
          <div className="flex items-center gap-2 text-on-surface-variant">
            <span className="material-symbols-outlined text-[18px] text-primary">call</span>
            <dt className="font-bold text-on-surface">{t('home.phoneLabel')}</dt>
          </div>
          <div className="flex items-center gap-2 text-on-surface-variant">
            <span className="material-symbols-outlined text-[18px] text-primary">location_on</span>
            <dt className="font-bold text-on-surface">{t('home.addressLabel')}</dt>
          </div>
        </dl>
      </section>

      {/* ورود پرسنل */}
      <div className="text-center">
        <Link
          to={canStaff ? '/clinic/appointments' : '/login'}
          className="inline-flex items-center gap-1 text-sm font-medium text-on-surface-variant transition-colors hover:text-primary"
        >
          <span className="material-symbols-outlined text-[16px]">admin_panel_settings</span>
          {t('home.staffLogin')}
        </Link>
      </div>

      {/* نوار شناور پایین — فقط موبایل */}
      <div className="fixed inset-x-0 bottom-0 z-40 border-t border-outline-variant/30 bg-surface/95 p-3 pb-[max(0.75rem,env(safe-area-inset-bottom))] backdrop-blur sm:hidden">
        <Link
          to="/book"
          className="flex h-12 items-center justify-center gap-2 rounded-2xl bg-primary text-sm font-extrabold text-on-primary shadow-md active:scale-[0.98]"
        >
          <span className="material-symbols-outlined text-[20px]">event_available</span>
          {t('home.bookNow')}
        </Link>
      </div>
    </div>
  );
}
