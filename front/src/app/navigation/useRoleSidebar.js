import { useMemo } from 'react';
import { useLocation } from 'react-router-dom';
import { useAuth } from '@/core/auth/useAuth';
import { PANELS } from './panels';
import { PANEL_SIDEBARS } from './panelSidebars';
import { bestActiveHref, panelKeyForRoles } from './siteNav';

/**
 * سایدبار پنل کلینیک — یک منبع واحد برای همهٔ پوسته‌ها.
 *
 * @param panelKeyOverride کلید پنل مسیر؛ اگر نباشد، برای کاربر واردشده
 *   «clinic» و برای مهمان `null` است.
 */
export const useRoleSidebar = (panelKeyOverride = null) => {
  const { pathname } = useLocation();
  const { isAuthenticated, roles, hasPermission } = useAuth();

  const panelKey = panelKeyOverride ?? panelKeyForRoles(isAuthenticated);

  const groups = useMemo(() => (panelKey ? PANEL_SIDEBARS[panelKey] ?? [] : []), [panelKey]);

  const activeHref = useMemo(
    () => bestActiveHref(pathname, groups.flatMap((group) => group.items.map((item) => item.href))),
    [groups, pathname],
  );

  return {
    panelKey,
    panel: panelKey ? PANELS[panelKey] : null,
    groups,
    activeHref,
    roles,
    hasPermission,
    isAuthenticated,
  };
};
