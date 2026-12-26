import { useMemo } from 'react';
import { NavLink } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { cn } from '@/core/utils/cn';
import { formatNumber } from '@/core/utils/persianNumber';

/**
 * ناوبری عمودی دسکتاپ پنل — جایگزین گریدِ لانچری برای سایدبار.
 *
 * آیتم فعال با پس‌زمینهٔ soft + نشانگر کناری؛ برچسب count از داده (badge)
 * بی‌خطر است چون از API می‌آید، نه دادهٔ درون‌خطی.
 */
export const NavList = ({ title, titleKey = null, items = [], userRoles = [], hasPermission = null }) => {
  const { t } = useTranslation('shell');
  const heading = titleKey ? t(titleKey) : title;
  const labelOf = (item) => (item.labelKey ? t(item.labelKey) : item.label);

  const visible = useMemo(
    () =>
      items.filter((item) => {
        if (item.hiddenForRoles?.some((role) => userRoles.includes(role))) return false;
        if (item.allowedForRoles && !item.allowedForRoles.some((role) => userRoles.includes(role))) return false;
        if (item.roles && !item.roles.some((role) => userRoles.includes(role))) return false;
        // گیت مجوز: اگر آیتم مجوز خواسته و سنجشگر موجود باشد، کاربر باید آن را داشته باشد.
        if (hasPermission) {
          if (item.permission && !hasPermission(item.permission)) return false;
          if (item.anyPermissions?.length && !item.anyPermissions.some((p) => hasPermission(p))) return false;
        }
        return true;
      }),
    [items, userRoles, hasPermission],
  );

  if (visible.length === 0) return null;

  return (
    <nav className="flex flex-col gap-1 px-3 py-3">
      {heading && (
        <p className="px-3 pb-1 pt-2 text-[11px] font-bold uppercase tracking-wide text-fg-subtle">
          {heading}
        </p>
      )}
      {visible.map((item) => (
        <NavLink
          key={item.key ?? item.href}
          to={item.href}
          title={labelOf(item)}
          className={({ isActive }) =>
            cn(
              'group relative flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium transition-colors',
              isActive
                ? 'bg-primary-soft text-primary-soft-fg shadow-sm ring-1 ring-primary/10'
                : 'text-fg-muted hover:bg-surface-2 hover:text-fg',
            )
          }
        >
          {({ isActive }) => (
            <>
              <span
                aria-hidden="true"
                className={cn(
                  'absolute inset-y-1.5 -start-3 w-1 rounded-full bg-primary transition-opacity',
                  isActive ? 'opacity-100' : 'opacity-0',
                )}
              />
              <span className={cn('material-symbols-outlined text-[20px]', isActive ? 'text-primary' : 'text-fg-subtle group-hover:text-fg')}>
                {item.icon}
              </span>
              <span className="flex-1 truncate">{labelOf(item)}</span>
              {item.badge > 0 && (
                <span className="flex h-5 min-w-5 items-center justify-center rounded-full bg-primary px-1.5 text-[11px] font-bold text-on-primary">
                  {item.badge > 99 ? '+۹۹' : formatNumber(item.badge)}
                </span>
              )}
            </>
          )}
        </NavLink>
      ))}
    </nav>
  );
};
