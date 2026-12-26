import { QueryClient } from '@tanstack/react-query';
import { isAppError } from '@/core/errors/AppError';

/**
 * کش سراسری React Query.
 *
 * ⚠️ تصمیم‌های مهم:
 *  • retry: فقط خطاهای 5xx و شبکه دوباره تلاش می‌شوند. تلاش دوباره برای ۴۰۱/۴۰۳
 *    بی‌فایده است و فقط تأخیر کاربر را زیاد می‌کند.
 *  • refetchOnWindowFocus=false: در سامانه‌های اداری، بازگشت به تب نباید
 *    جدول را وسط کار کاربر بازخوانی کند. هر صفحهٔ حساس می‌تواند خودش روشن کند.
 *  • staleTime=30s: جلوگیری از موج درخواست هنگام جابه‌جایی سریع بین صفحات.
 */
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      gcTime: 5 * 60_000,
      refetchOnWindowFocus: false,
      retry: (failureCount, error) => {
        if (failureCount >= 2) return false;
        if (isAppError(error)) {
          if (error.isNetwork) return true;
          return error.status >= 500;
        }
        return false;
      },
    },
    mutations: {
      retry: false,
    },
  },
});
