/**
 * پیکربندی ناوبری سایت کلینیک.
 *
 * فقط دو چیز این‌جاست: نوبار پایین موبایل و توابع کمکی تطبیق مسیر.
 * منوی سایت (شرکت‌ها، دامداری، آگهی و…) حذف شده است.
 */

/** نوبار پایین موبایل — مسیرهای اصلی کلینیک. */
export const SITE_BOTTOM_NAV = [
  { key: 'home', href: '/', icon: 'cottage', labelKey: 'nav.home', guestLocked: false },
  { key: 'appointments', href: '/clinic/appointments', icon: 'calendar_month', labelKey: 'nav.clinicAppointments', guestLocked: true },
  { key: 'patients', href: '/clinic/patients', icon: 'group', labelKey: 'nav.clinicPatients', guestLocked: true },
  { key: 'doctors', href: '/clinic/doctors', icon: 'medical_services', labelKey: 'nav.clinicDoctors', guestLocked: true },
];

/**
 * نوبار پایین موبایلِ **داخل پنل** — فقط مسیرهای `/clinic/*` تا پوستهٔ پنل و
 * نوبار هرگز با بیرون‌رفتن به سایت محو نشود. «خانه» = پیشخوان پنل.
 */
export const PANEL_BOTTOM_NAV = [
  { key: 'home', href: '/clinic/appointments', icon: 'space_dashboard', labelKey: 'nav.panelHome' },
  { key: 'queue', href: '/clinic/queue', icon: 'format_list_numbered', labelKey: 'nav.clinicQueue' },
  { key: 'patients', href: '/clinic/patients', icon: 'group', labelKey: 'nav.clinicPatients' },
  { key: 'reports', href: '/clinic/reports', icon: 'insights', labelKey: 'nav.clinicReports' },
];

/** آیا مسیر فعلی با لینک منو منطبق است؟ (خانه فقط تطابق دقیق) */
export const isActiveRoute = (pathname, href) => {
  if (href === '/') return pathname === '/';
  if (pathname === href) return true;
  return pathname.startsWith(`${href}/`);
};

/** فعال‌ترین لینک (بلندترین انطباق) — برای هایلایت دقیق در منو. */
export const bestActiveHref = (pathname, hrefs) => {
  let best = null;
  for (const href of hrefs) {
    if (!isActiveRoute(pathname, href)) continue;
    if (!best || href.length > best.length) best = href;
  }
  return best;
};

/**
 * کلید پنل کاربر. تنها پنل این پروژه «clinic» است؛ فقط برای کاربر واردشده
 * برمی‌گردد تا مهمان پوستهٔ پنل نبیند.
 */
export const panelKeyForRoles = (isAuthenticated) => (isAuthenticated ? 'clinic' : null);
