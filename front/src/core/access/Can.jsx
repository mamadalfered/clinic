import { useAuthStore } from '@/core/auth/auth.store';

/**
 * نمایش شرطی بر اساس مجوز.
 *
 * ⚠️ این فقط UX است، نه امنیت: کاربر می‌تواند کد فرانت را تغییر دهد. سرور
 * همان مجوز را مستقل بررسی می‌کند.
 */
export const Can = ({ permission, anyOf, fallback = null, children }) => {
  const allowed = useAuthStore((state) => {
    const owned = state.user?.permissions ?? [];

    if (anyOf?.length) return anyOf.some((item) => owned.includes(item));
    if (permission) return owned.includes(permission);
    return true;
  });

  return allowed ? children : fallback;
};
