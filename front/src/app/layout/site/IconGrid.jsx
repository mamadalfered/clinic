import { useMemo } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { cn } from '@/core/utils/cn';
import { formatNumber } from '@/core/utils/persianNumber';

/**
 * گرید آیکونی منو — همان الگوی «کارت مربعی» پروتوتایپ (صفحهٔ خدمات/سایدبار).
 * هر آیتم: کادر ۴۸×۴۸ + برچسب زیرش؛ آیتم فعال با پس‌زمینهٔ primary.
 */
export const IconGrid = ({ title, titleKey = null, items, activeHref, userRoles }) => {
  const { t } = useTranslation('shell');
  const heading = titleKey ? t(titleKey) : title;
  const labelOf = (item) => (item.labelKey ? t(item.labelKey) : item.label);

  const groups = useMemo(() => {
    // Filter items based on roles
    // 1. Remove items that are hidden for the user's roles
    // 2. Keep items that are either not role-restricted or the user has the required role
    const filteredItems = items.filter((item) => {
      // If item has guest: false and user is not authenticated, hide it
      if (item.guest === false) {
        // This is handled by PanelLayout, but we also check here
        return true; // PanelLayout already filters guest items
      }

      // If item has hiddenForRoles, hide it if user has any of those roles
      if (item.hiddenForRoles && userRoles) {
        if (item.hiddenForRoles.some((role) => userRoles.includes(role))) {
          return false;
        }
      }

      // If item has allowedForRoles, show it only if user has one of those roles
      if (item.allowedForRoles && userRoles) {
        if (!item.allowedForRoles.some((role) => userRoles.includes(role))) {
          return false;
        }
      }

      // If item has roles (positive restriction), show only if user has one of those roles
      if (item.roles && userRoles) {
        if (!item.roles.some((role) => userRoles.includes(role))) {
          return false;
        }
      }

      return true;
    });

    return filteredItems;
  }, [items, userRoles]);

  return (
    <>
      <div className="p-3">
        {heading ? <div className="px-3 py-2 text-label-sm text-outline">{heading}</div> : null}
        <div className="grid grid-cols-3 gap-x-2 gap-y-3 px-2">
          {groups.map((item) => {
            const isActive = item.href === activeHref;
            return (
              <Link
                key={item.key ?? item.href}
                to={item.href}
                title={labelOf(item)}
                aria-label={item.badge > 0 ? `${labelOf(item)} (${formatNumber(item.badge)})` : labelOf(item)}
                className="flex flex-col items-center gap-1.5 transition active:scale-95"
              >
                <span
                  className={cn(
                    'relative flex h-12 w-12 items-center justify-center rounded-xl shadow-sm',
                    isActive ? 'bg-primary' : 'border border-primary/15 bg-surface-container-lowest',
                  )}
                >
                  <span
                    className={cn(
                      'material-symbols-outlined text-[20px] md:text-[24px]',
                      /* آیتم فعال: آیکون سفید روی جعبهٔ primary — همان پروتوتایپ. */
                      isActive ? 'text-on-primary' : 'text-primary',
                    )}
                  >
                    {item.icon}
                  </span>
                  {item.badge > 0 && (
                    <span
                      aria-hidden="true"
                      className="absolute -right-1.5 -top-1.5 flex h-[18px] min-w-[18px] items-center justify-center rounded-full bg-error px-1 text-[10px] font-bold leading-none text-on-error ring-2 ring-surface-container-lowest"
                    >
                      {item.badge > 99 ? '+۹۹' : formatNumber(item.badge)}
                    </span>
                  )}
                </span>
                <span
                  className={cn(
                    'text-center text-label-sm leading-tight',
                    isActive ? 'font-bold text-primary' : 'text-on-surface',
                  )}
                >
                  {labelOf(item)}
                </span>
              </Link>
            );
          })}
        </div>
      </div>
      <div className="mx-3 h-px bg-outline-variant/30" />
    </>
  );
};
