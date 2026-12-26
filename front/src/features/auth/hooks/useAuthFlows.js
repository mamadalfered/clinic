import { useMemo } from 'react';
import { useMutation, useQuery } from '@tanstack/react-query';
import { QUERY_KEYS } from '@/core/api/queryKeys';
import { useAuthStore } from '@/core/auth/auth.store';
import { t } from '@/core/i18n';
import { toast } from '@/core/ui/toast.store';
import { pendingOtp } from '@/core/auth/pendingOtp';
import { authApi } from '@/features/auth/services/authApi';

/**
 * هوک‌های جریان ورود.
 *
 * قاعده: صفحه فقط «چه زمانی» را می‌داند؛ «چطور» (فراخوانی API، ذخیرهٔ نشست،
 * توست، پاک‌کردن pendingOtp) این‌جاست.
 */

export const useAuthRoles = () =>
  useQuery({
    queryKey: QUERY_KEYS.auth.roles,
    queryFn: () => authApi.roles(),
    staleTime: 10 * 60_000,
  });

export const useRequestOtp = () =>
  useMutation({
    mutationFn: (mobile) => authApi.requestOtp({ mobile }),
    onSuccess: (_challenge, mobile) => {
      pendingOtp.set(mobile);
    },
  });

/**
 * تأیید کد و ساخت نشست.
 *
 * ⚠️ `setSession` را از استور می‌گیریم (نه از props) تا این هوک در هر
 * صفحه‌ای قابل استفاده باشد؛ ریدایرکت به عهدهٔ صفحه است.
 */
export const useVerifyOtp = () => {
  const setSession = useAuthStore((state) => state.setSession);

  return useMutation({
    mutationFn: ({ mobile, code }) => authApi.verifyOtp({ mobile, code }),
    onSuccess: (session) => {
      setSession({
        user: session.user,
        accessToken: session.accessToken,
        refreshToken: session.refreshToken,
      });
      pendingOtp.clear();
    },
  });
};

export const useCompleteProfile = () => {
  const setSession = useAuthStore((state) => state.setSession);

  return useMutation({
    mutationFn: (payload) => authApi.completeProfile(payload),
    onSuccess: (session) => {
      setSession({
        user: session.user,
        accessToken: session.accessToken,
        refreshToken: session.refreshToken,
      });
      toast.success(t('auth:profile.completed'));
    },
  });
};

/** ورود بوت‌استرپ مدیر با ایمیل/رمز (بدون OTP). */
export const usePasswordLogin = () => {
  const setSession = useAuthStore((state) => state.setSession);

  return useMutation({
    mutationFn: (payload) => authApi.login(payload),
    onSuccess: (session) => {
      setSession({
        user: session.user,
        accessToken: session.accessToken,
        refreshToken: session.refreshToken,
      });
    },
  });
};

/** نقش‌ها به‌صورت آرایهٔ پایدار (برای useMemo در صفحه). */
export const useRoleOptions = () => {
  const query = useAuthRoles();
  const roles = useMemo(() => query.data ?? [], [query.data]);

  return { ...query, roles };
};
