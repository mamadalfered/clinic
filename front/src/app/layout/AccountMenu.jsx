import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/core/auth/useAuth';
import { useLogout } from '@/core/auth/useLogout';

/** منوی حساب هدر — ورود، پنل کلینیک و خروج. */
export const AccountMenu = () => {
  const { t } = useTranslation('shell');
  const { isAuthenticated, user } = useAuth();
  const { logout, isPending } = useLogout();
  const [open, setOpen] = useState(false);
  const boxRef = useRef(null);

  useEffect(() => {
    if (!open) return undefined;
    const onDown = (event) => {
      if (boxRef.current && !boxRef.current.contains(event.target)) setOpen(false);
    };
    document.addEventListener('mousedown', onDown);
    return () => document.removeEventListener('mousedown', onDown);
  }, [open]);

  if (!isAuthenticated) {
    return (
      <Link
        to="/login"
        className="flex h-10 items-center gap-1.5 rounded-xl bg-primary px-3 text-label-md font-bold text-primary-fg"
      >
        <span className="material-symbols-outlined text-[20px]">login</span>
        {t('account.signIn')}
      </Link>
    );
  }

  return (
    <div ref={boxRef} className="relative">
      <button
        type="button"
        aria-label={t('account.menuAria')}
        onClick={() => setOpen((value) => !value)}
        className="flex h-11 w-11 items-center justify-center rounded-xl text-on-surface transition-colors hover:bg-surface-container-high"
      >
        <span className="material-symbols-outlined text-[22px]">account_circle</span>
      </button>

      {open && (
        <div className="absolute end-0 top-12 w-52 overflow-hidden rounded-xl border border-outline/40 bg-surface shadow-lg">
          <div className="border-b border-outline/40 px-3 py-2">
            <p className="truncate text-sm font-bold">{user?.fullName || t('account.guestName')}</p>
          </div>
          <Link
            to="/me"
            onClick={() => setOpen(false)}
            className="flex items-center gap-2 px-3 py-2 text-sm hover:bg-surface-container"
          >
            <span className="material-symbols-outlined text-[18px]">event_available</span>
            {t('nav.myAppointments')}
          </Link>
          <Link
            to="/clinic/appointments"
            onClick={() => setOpen(false)}
            className="flex items-center gap-2 px-3 py-2 text-sm hover:bg-surface-container"
          >
            <span className="material-symbols-outlined text-[18px]">local_hospital</span>
            {t('nav.clinicPanel')}
          </Link>
          <button
            type="button"
            disabled={isPending}
            onClick={() => logout()}
            className="flex w-full items-center gap-2 px-3 py-2 text-sm text-error hover:bg-surface-container disabled:opacity-60"
          >
            <span className="material-symbols-outlined text-[18px]">logout</span>
            {isPending ? t('account.loggingOut') : t('account.logout')}
          </button>
        </div>
      )}
    </div>
  );
};
