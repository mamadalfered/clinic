import { useAuthStore } from '@/core/auth/auth.store';

/**
 * دسترسی به وضعیت احراز هویت در کامپوننت‌ها.
 *
 * ⚠️ از selectorهای جدا استفاده می‌شود، نه بازگرداندن یک object تازه؛
 * بازگرداندن object تازه در هر رندر باعث حلقهٔ بی‌پایان useSyncExternalStore
 * می‌شود (خطای «getSnapshot should be cached»).
 */
export const useAuth = () => {
  const user = useAuthStore((state) => state.user);
  const status = useAuthStore((state) => state.status);
  const hasPermission = useAuthStore((state) => state.hasPermission);
  const hasAnyPermission = useAuthStore((state) => state.hasAnyPermission);
  const hasRole = useAuthStore((state) => state.hasRole);

  return {
    user,
    status,
    isAuthenticated: status === 'authenticated',
    isLoading: status === 'loading',
    hasPermission,
    hasAnyPermission,
    hasRole,
    permissions: user?.permissions ?? [],
    roles: user?.roles ?? [],
  };
};

/** آیا کاربر جاری این مجوز را دارد؟ (برای پنهان‌کردن دکمه/منو، نه امنیت) */
export const usePermission = (permission) =>
  useAuthStore((state) => state.user?.permissions?.includes(permission) ?? false);

export const useAnyPermission = (permissions = []) =>
  useAuthStore((state) =>
    permissions.length
      ? permissions.some((permission) => state.user?.permissions?.includes(permission))
      : true,
  );
