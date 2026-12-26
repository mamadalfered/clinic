import { Outlet } from 'react-router-dom';
import { PANEL_BOTTOM_NAV } from '@/app/navigation/siteNav';
import { useRoleSidebar } from '@/app/navigation/useRoleSidebar';
import { AppHeader } from './AppHeader';
import { AppSidebar } from './AppSidebar';
import { BottomNav } from './site/BottomNav';

/** پوستهٔ پنل کلینیک — هدر مشترک، سایدبار عمودی دسکتاپ و نوبار موبایل. */
export const PanelLayout = ({ panelKey = 'clinic' }) => {
  const { panel, groups, roles, hasPermission } = useRoleSidebar(panelKey);

  return (
    <div className="flex min-h-screen flex-col bg-canvas text-fg antialiased selection:bg-primary/10">
      <AppHeader panel={panel} />

      <div className="flex w-full flex-1 pt-16">
        <AppSidebar groups={groups} userRoles={roles} hasPermission={hasPermission} />

        <main className="min-w-0 flex-1 pb-24 lg:pb-0">
          <Outlet />
        </main>
      </div>

      <BottomNav
        items={PANEL_BOTTOM_NAV}
        locked={false}
      />
    </div>
  );
};
