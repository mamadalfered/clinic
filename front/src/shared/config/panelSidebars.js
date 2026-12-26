/**
 * گروه‌های سایدبار پنل — فقط پنل کلینیک.
 *
 * ⚠️ فیلد `permission` با مجوزهای بک‌اند هم‌نام است؛ آیتمی که مجوزش را کاربر
 * نداشته باشد در `NavList` مخفی می‌شود (مطابق ماتریس `RolePermissions`).
 */
import { PERMISSIONS } from '@/core/access/permissions';

export const PANEL_SIDEBARS = {
  clinic: [
    {
      titleKey: 'groups.ops',
      items: [
        { href: '/clinic/appointments', icon: 'calendar_month', labelKey: 'nav.clinicAppointments' },
        { href: '/clinic/queue', icon: 'format_list_numbered', labelKey: 'nav.clinicQueue' },
        { href: '/clinic/waitlist', icon: 'hourglass_top', labelKey: 'nav.clinicWaitlist' },
        { href: '/clinic/inventory', icon: 'inventory_2', labelKey: 'nav.clinicInventory', permission: PERMISSIONS.INVENTORY_READ },
        { href: '/clinic/patients', icon: 'group', labelKey: 'nav.clinicPatients' },
        { href: '/clinic/doctors', icon: 'medical_services', labelKey: 'nav.clinicDoctors' },
        { href: '/clinic/specialties', icon: 'category', labelKey: 'nav.clinicSpecialties', permission: PERMISSIONS.SPECIALTIES_MANAGE },
        { href: '/clinic/billing', icon: 'account_balance', labelKey: 'nav.clinicBilling', permission: PERMISSIONS.BILLING_READ },
        { href: '/clinic/reports', icon: 'insights', labelKey: 'nav.clinicReports', permission: PERMISSIONS.REPORTS_READ },
      ],
    },
    {
      titleKey: 'groups.settings',
      items: [
        { href: '/', icon: 'cottage', labelKey: 'nav.siteHome' },
      ],
    },
  ],
};
