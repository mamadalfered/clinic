import { useEffect } from 'react';
import { BrowserRouter, useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { QueryClientProvider } from '@tanstack/react-query';
import { queryClient } from '@/core/query/queryClient';
import { scheduleFromStoredToken } from '@/core/api/http';
import { useAuthStore } from '@/core/auth/auth.store';
import { useLanguage } from '@/core/i18n/useLanguage';
import { hasLanguagePreference } from '@/core/i18n';
import { useSiteConfig } from '@/shared/hooks/useSiteConfig';
import { toast } from '@/core/ui/toast.store';
import { ToastViewport } from '@/shared/ui/ToastViewport';
import { ErrorBoundary } from '@/app/ErrorBoundary';

/**
 * پل رویدادهای HTTP و وضعیت احراز هویت.
 *
 * <para>
 * http.js نمی‌تواند مستقیم store یا router را import کند (وابستگی چرخه‌ای).
 * به‌جای آن رویداد روی window می‌فرستد و این‌جا به وضعیت/مسیر تبدیل می‌شود.
 * </para>
 */
const AuthEvents = () => {
  const setUser = useAuthStore((state) => state.setUser);
  const clearSession = useAuthStore((state) => state.clearSession);
  const navigate = useNavigate();
  const { t } = useTranslation('common');

  useEffect(() => {
    const onExpired = () => {
      clearSession();
      toast.error(t('toasts.sessionExpired'));
      navigate('/login', { replace: true });
    };

    const onRefreshed = (event) => {
      if (event.detail) setUser(event.detail);
    };

    window.addEventListener('auth:expired', onExpired);
    window.addEventListener('auth:refreshed', onRefreshed);

    /* موبایل/PWA: وقتی تب از background برمی‌گردد، تمدید را دوباره زمان‌بندی کن. */
    const onVisibility = () => {
      if (document.visibilityState === 'visible') scheduleFromStoredToken();
    };
    document.addEventListener('visibilitychange', onVisibility);

    return () => {
      window.removeEventListener('auth:expired', onExpired);
      window.removeEventListener('auth:refreshed', onRefreshed);
      document.removeEventListener('visibilitychange', onVisibility);
    };
  }, [clearSession, navigate, setUser, t]);

  return null;
};

/**
 * زبان جاری را با زبان‌های فعال سایت و زبان پیش‌فرض ادمین هم‌تراز می‌کند.
 *
 * - زبان جاری غیرمجاز ⇒ سوئیچ به زبان پیش‌فرض (اگر مجاز باشد) وگرنه اولین
 *   زبان فعال؛ کاربر در رابط غیرمجاز نمی‌ماند.
 * - کاربری که هرگز زبانی انتخاب نکرده (نه سوییچ، نه `?lang=`) ⇒ زبان
 *   پیش‌فرض ادمین را می‌گیرد. انتخاب قبلی کاربر دست‌نخورده می‌ماند.
 * - تا قبل از رسیدن پیکربندی کاری انجام نمی‌شود (تا هنگام خطای شبکه، زبان
 *   تغییر نکند). سوئیچ خودکار «انتخاب کاربر» ثبت نمی‌شود.
 */
const LanguageGate = () => {
  const { language, changeLanguage } = useLanguage();
  const { languages, defaultLanguage, isLoaded } = useSiteConfig();
  const allowedKey = languages.join('|');
  const preferred = languages.includes(defaultLanguage) ? defaultLanguage : languages[0];

  useEffect(() => {
    if (!isLoaded || !languages.length) return;

    if (!languages.includes(language)) {
      void changeLanguage(preferred, { userInitiated: false });
      return;
    }

    if (!hasLanguagePreference() && language !== preferred) {
      void changeLanguage(preferred, { userInitiated: false });
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [isLoaded, allowedKey, language, preferred]);

  return null;
};

/* مرز خطای آگاه از مسیر: با تغییر pathname ریست می‌شود تا «Back» بعد از
   یک خطای موقت، صفحهٔ سالم را بدون رفرش کامل نشان دهد. داخل BrowserRouter
   است چون به useLocation نیاز دارد؛ مرز بیرونی تورِ بالای اپ را می‌گیرد. */
const RouteErrorBoundary = ({ children }) => {
  const location = useLocation();
  return <ErrorBoundary resetKey={location.pathname}>{children}</ErrorBoundary>;
};

export const AppProviders = ({ children }) => (
  <ErrorBoundary>
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <AuthEvents />
        <LanguageGate />
        <RouteErrorBoundary>{children}</RouteErrorBoundary>
        <ToastViewport />
      </BrowserRouter>
    </QueryClientProvider>
  </ErrorBoundary>
);
