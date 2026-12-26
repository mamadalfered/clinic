import { useCallback, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useQueryClient } from '@tanstack/react-query';
import { tokenStorage } from '@/core/storage';
import { useAuthStore } from '@/core/auth/auth.store';
import { toast } from '@/core/ui/toast.store';
import { api } from '@/core/api/http';
import { t } from '@/core/i18n';

/**
 * خروج از حساب کاربری.
 *
 * ⚠️ چرا در core و نه فیچر auth: پنل‌ها و صفحه‌های مختلف به آن نیاز دارند و
 * import بین دو فیچر باید ممنوع بماند (check:boundaries).
 *
 * ⚠️ پاک‌کردن نشست محلی حتی وقتی سرور پاسخ نمی‌دهد هم انجام می‌شود؛ وگرنه
 * کاربر در حالت آفلاین یا با توکن باطل‌شده هرگز نمی‌تواند خارج شود.
 * ⚠️ کش کوئری‌ها پاک می‌شود تا دادهٔ نقش قبلی پس از ورود نقش دیگر دیده نشود.
 */
export const useLogout = () => {
  const clearSession = useAuthStore((state) => state.clearSession);
  const queryClient = useQueryClient();
  const navigate = useNavigate();
  const [isPending, setIsPending] = useState(false);

  const logout = useCallback(
    async ({ allDevices = false } = {}) => {
      setIsPending(true);

      try {
        await api.post('/auth/logout', { refreshToken: tokenStorage.getRefresh(), allDevices });
      } catch {
        /* نشست ممکن است قبلاً منقضی شده باشد؛ خروج محلی باید انجام شود. */
      } finally {
        clearSession();
        queryClient.clear();
        setIsPending(false);
        toast.success(t('toasts.loggedOut', { ns: 'common' }));
        navigate('/login', { replace: true });
      }
    },
    [clearSession, navigate, queryClient],
  );

  return { logout, isPending };
};
