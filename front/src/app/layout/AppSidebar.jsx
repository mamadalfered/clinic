import { useTranslation } from 'react-i18next';
import { NavList } from './site/NavList';

/**
 * سایدبار دسکتاپ پنل — ناوبری عمودی (نه گرید لانچری).
 *
 * گروه‌ها را از `useRoleSidebar` می‌گیرد؛ موبایل سایدبار ندارد و نوبار پایین
 * کار می‌کند.
 */
export const AppSidebar = ({ groups = [], userRoles = [], hasPermission = null }) => {
  const { t } = useTranslation('shell');

  if (!groups.length) return null;

  return (
    <aside className="sticky top-16 hidden h-[calc(100vh-4rem)] w-64 shrink-0 flex-col overflow-y-auto border-e border-border bg-surface py-2 lg:flex xl:w-72">
      {groups.map((group, index) => (
        <div key={group.key ?? group.titleKey ?? index}>
          {index > 0 && <div className="mx-4 my-1 h-px bg-border" />}
          <NavList
            title={group.titleKey ? t(group.titleKey) : group.title}
            items={group.items}
            userRoles={userRoles}
            hasPermission={hasPermission}
          />
        </div>
      ))}
    </aside>
  );
};
