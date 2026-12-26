/**
 * ادغام کلاس‌های Tailwind — جایگزین سبک و بدون وابستگی برای clsx.
 * مقدارهای falsy (false، null، undefined، '') حذف می‌شوند.
 */
export const cn = (...classes) => classes.filter(Boolean).join(' ');
