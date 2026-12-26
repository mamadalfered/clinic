import { Link, useLocation } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/core/auth/useAuth';
import { cn } from '@/core/utils/cn';
import { isActiveRoute } from '@/app/navigation/siteNav';

/**
 * نوبار پایین موبایل (شناور، شیشه‌ای) با دایرهٔ فعال.
 * CSS مربوط به `.ifarm-bn` در `index.css` است تا هش استایل پایدار بماند.
 *
 * ⚠️ `locked` برای کاربر بدون ورود است: هر آیتمی که `guestLocked` دارد به‌جای
 * لینک، دکمه رندر می‌شود و پیام «وارد حساب کاربری خود شوید» را بالا می‌آورد
 * (در پنل‌ها کاربر همیشه وارد است، پس عملاً قفلی رندر نمی‌شود).
 */
export const BottomNav = ({ items, locked = false, onLocked }) => {
  const { pathname } = useLocation();
  const { t } = useTranslation('shell');
  const { hasPermission } = useAuth();
  const visibleItems = items.filter(
    (item) => !item.requiresPermission || hasPermission(item.requiresPermission),
  );

  return (
    <nav className="ifarm-bn pb-safe fixed inset-x-0 bottom-0 z-50 lg:hidden">
      <ul className="mx-3 mb-3 flex h-16 items-stretch rounded-2xl border border-outline-variant/25 bg-surface-container-lowest/90 px-2 shadow-nav backdrop-blur-xl">
        {visibleItems.map((item) => {
          const active = isActiveRoute(pathname, item.href);
          const isLocked = locked && item.guestLocked;

          const content = (
            <>
              <span className="material-symbols-outlined ifarm-nb-ico text-[22px]">{item.icon}</span>
              <span className="text-label-sm">{t(item.labelKey)}</span>
            </>
          );

          return (
            <li key={item.key ?? item.href} className={cn('relative h-full flex-1', active && 'is-active')}>
              <span className="ifarm-nb-circle" aria-hidden="true">
                <span className="material-symbols-outlined text-[23px]">{item.icon}</span>
              </span>

              {isLocked ? (
                <button
                  type="button"
                  onClick={() => onLocked?.(item)}
                  aria-label={t('nav.lockedAria', { label: t(item.labelKey) })}
                  className="flex h-full w-full flex-col items-center justify-center gap-0.5 text-on-surface-variant transition-colors active:scale-95"
                >
                  {content}
                </button>
              ) : (
                <Link
                  to={item.href}
                  className={cn(
                    'flex h-full flex-col items-center justify-center gap-0.5',
                    active ? 'font-semibold text-primary' : 'text-on-surface-variant',
                  )}
                >
                  {content}
                </Link>
              )}
            </li>
          );
        })}
      </ul>
    </nav>
  );
};
