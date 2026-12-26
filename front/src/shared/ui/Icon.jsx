import { cn } from '@/core/utils/cn';

/**
 * آیکون — فونت «Material Symbols Outlined» محلی (public/assets/fonts).
 *
 * ⚠️ چرا فونت و نه SVG دستی: پروتوتایپ HTML (Knowledge/html) از همین فونت با
 * نام‌های استاندارد متریال استفاده می‌کند (agriculture، campaign، checklist،
 * storefront، …). استفاده از همان مجموعه، ظاهر صفحه‌ها را عیناً حفظ می‌کند و
 * برای هر آیکون جدید نیازی به افزودن SVG نیست.
 *
 * نام‌های قدیمی قالب (menu، close، ...) به نام متریال نگاشت شده‌اند تا
 * کامپوننت‌های موجود نشکنند.
 */
const ALIASES = {
  items: 'inventory_2',
  plus: 'add',
  close: 'close',
  chevron: 'chevron_left',
  sun: 'light_mode',
  moon: 'dark_mode',
  trash: 'delete',
  shield: 'shield',
  user: 'person',
  eye: 'visibility',
  refresh: 'refresh',
  menu: 'menu',
  search: 'search',
  dashboard: 'dashboard',
  logout: 'logout',
  edit: 'edit',
};

export const Icon = ({ name, className, size = 20, filled = false, weight, title }) => (
  <span
    className={cn('material-symbols-outlined', className)}
    style={{
      fontSize: size,
      fontVariationSettings: `"FILL" ${filled ? 1 : 0}, "wght" ${weight ?? 400}, "GRAD" 0, "opsz" 24`,
    }}
    aria-hidden={title ? undefined : 'true'}
    role={title ? 'img' : undefined}
    aria-label={title}
  >
    {ALIASES[name] ?? name}
  </span>
);
