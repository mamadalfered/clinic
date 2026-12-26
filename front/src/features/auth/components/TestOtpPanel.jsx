import { useCallback, useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useNavigate } from 'react-router-dom';
import { roleLabel } from '@/core/access/roles';
import { authApi } from '@/features/auth/services/authApi';
import { useVerifyOtp } from '@/features/auth/hooks/useAuthFlows';

const KEY_STORAGE = 'clinic.otpTestKey';

/**
 * پنل تست OTP — پایین صفحهٔ ورود.
 *
 * ⚠️ کدها فقط وقتی برمی‌گردند که کلید تست درست باشد
 * (`Otp:TestPanelKey` در سرور). این پنل برای تست دستی نقش‌هاست و جای
 * جریان واقعی OTP/پیامک را نمی‌گیرد. کدها در sessionStorage ذخیره نمی‌شوند.
 */
export const TestOtpPanel = () => {
  const { t } = useTranslation('auth');
  const navigate = useNavigate();
  const verifyOtp = useVerifyOtp();
  const [open, setOpen] = useState(false);
  const [key, setKey] = useState(() => {
    try {
      return sessionStorage.getItem(KEY_STORAGE) ?? '';
    } catch {
      return '';
    }
  });
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [now, setNow] = useState(() => Date.now());

  const load = useCallback(
    async (candidate = key) => {
      if (!candidate.trim()) {
        setError(t('testPanel.keyRequired'));
        return;
      }

      setLoading(true);
      setError('');

      try {
        const data = await authApi.testOtpDirectory(candidate.trim());
        const list = Array.isArray(data) ? data : [];
        setItems(list);
        try {
          sessionStorage.setItem(KEY_STORAGE, candidate.trim());
        } catch {
          /* حافظهٔ مرورگر در حالت private — بی‌صدا */
        }
        setNow(Date.now());
      } catch (loadError) {
        setItems([]);
        setError(
          loadError?.status === 404 || loadError?.status === 403
            ? t('testPanel.invalidKey')
            : (loadError?.message ?? t('testPanel.loadFailed')),
        );
      } finally {
        setLoading(false);
      }
    },
    [key, t],
  );

  useEffect(() => {
    if (!open) return undefined;
    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, [open]);

  const togglePanel = () => {
    const next = !open;
    setOpen(next);
    if (next && key && !items.length && !loading) void load(key);
  };

  const nextExpiry = useMemo(() => {
    if (!items.length) return 0;
    return Math.min(...items.map((item) => Number(item.expiresAtUnixMs) || Date.parse(item.expiresAt) || 0));
  }, [items]);

  useEffect(() => {
    if (!open || !items.length || !nextExpiry || loading) return undefined;
    if (now < nextExpiry) return undefined;

    // به‌جای setState همگام در effect، تمدید را در tick بعدی اجرا کن.
    const timer = window.setTimeout(() => void load(key), 0);
    return () => window.clearTimeout(timer);
  }, [now, nextExpiry, open, items.length, loading, key, load]);

  const remainingOf = (item) => {
    const expiry = Number(item.expiresAtUnixMs) || Date.parse(item.expiresAt) || 0;
    return Math.max(0, Math.ceil((expiry - now) / 1000));
  };

  const handleLogin = (item) => {
    if (verifyOtp.isPending) return;

    setError('');
    verifyOtp.mutate(
      { mobile: item.mobile, code: item.code },
      {
        onSuccess: () => {
          navigate('/clinic/appointments', { replace: true });
        },
        onError: (loginError) =>
          setError(loginError?.message ?? t('testPanel.loginFailed')),
      },
    );
  };

  return (
    <div className="w-full max-w-md mx-auto px-6 pb-10">
      <div className="rounded-2xl border border-outline-variant/50 bg-surface-container-lowest shadow-sm">
        <button
          type="button"
          onClick={togglePanel}
          className="w-full flex items-center justify-between gap-2 px-4 py-3 text-right"
          aria-expanded={open}
        >
          <span className="flex items-center gap-2 text-label-md font-bold text-on-surface">
            <span aria-hidden="true" className="text-body-md">
              🧪
            </span>
            {t('testPanel.title')}
          </span>
          <span aria-hidden="true" className="text-headline-sm leading-none text-on-surface-variant">
            {open ? '−' : '+'}
          </span>
        </button>

        {open && (
          <div className="px-4 pb-4 flex flex-col gap-3">
            <p className="text-label-sm text-on-surface-variant leading-relaxed">
              {t('testPanel.hint')}
            </p>
            <p className="text-label-sm text-on-surface-variant leading-relaxed">
              {t('testPanel.countryHint')}
            </p>
            <p className="text-label-sm font-bold text-error leading-relaxed">
              {t('testPanel.warning')}
            </p>

            <div className="flex flex-col sm:flex-row gap-2">
              <input
                type="password"
                dir="ltr"
                value={key}
                onChange={(event) => setKey(event.target.value)}
                placeholder={t('testPanel.keyPlaceholder')}
                aria-label={t('testPanel.keyLabel')}
                className="flex-1 h-11 rounded-xl border-2 border-outline-variant/30 bg-surface-container-low px-3 text-body-sm text-on-surface outline-none focus:border-primary"
              />
              <button
                type="button"
                onClick={() => load()}
                disabled={loading}
                className="h-11 rounded-xl bg-primary text-on-primary text-label-md font-bold px-4 disabled:opacity-50"
              >
                {loading ? t('testPanel.loading') : t('testPanel.load')}
              </button>
            </div>

            {error && (
              <p role="alert" className="text-label-sm text-error">
                {error}
              </p>
            )}

            {items.length > 0 && (
              <>
                <div className="overflow-x-auto rounded-xl border border-outline-variant/40">
                  <table className="w-full text-label-sm">
                    <thead className="bg-surface-container-low text-on-surface-variant">
                      <tr>
                        <th className="px-2 py-2 text-right font-medium">{t('testPanel.role')}</th>
                        <th className="px-2 py-2 text-right font-medium">{t('testPanel.mobile')}</th>
                        <th className="px-2 py-2 text-right font-medium">{t('testPanel.code')}</th>
                        <th className="px-2 py-2 text-right font-medium">{t('testPanel.expires')}</th>
                        <th className="px-2 py-2 text-right font-medium">{t('testPanel.action')}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {items.map((item) => {
                        const remaining = remainingOf(item);
                        return (
                          <tr key={item.role} className="border-t border-outline-variant/30">
                            <td className="px-2 py-2 text-on-surface">{roleLabel(item.role)}</td>
                            <td className="px-2 py-2 text-on-surface-variant" dir="ltr">
                              {item.mobile}
                            </td>
                            <td className="px-2 py-2">
                              <code className="font-mono text-body-md font-bold text-primary" dir="ltr">
                                {item.code}
                              </code>
                            </td>
                            <td className="px-2 py-2 text-on-surface-variant" dir="ltr">
                              {remaining > 0
                                ? t('testPanel.seconds', { count: remaining })
                                : t('testPanel.expired')}
                            </td>
                            <td className="px-2 py-2">
                              <button
                                type="button"
                                onClick={() => handleLogin(item)}
                                disabled={remaining <= 0 || verifyOtp.isPending}
                                className="rounded-lg bg-primary px-2.5 py-1 text-label-sm font-bold text-on-primary disabled:opacity-50"
                              >
                                {verifyOtp.isPending && verifyOtp.variables?.mobile === item.mobile
                                  ? t('testPanel.loggingIn')
                                  : t('testPanel.login')}
                              </button>
                            </td>
                          </tr>
                        );
                      })}
                    </tbody>
                  </table>
                </div>

                <div className="flex items-center justify-between gap-2">
                  <span className="text-label-sm text-on-surface-variant">{t('testPanel.auto')}</span>
                  <button
                    type="button"
                    onClick={() => load()}
                    disabled={loading}
                    className="text-label-sm text-primary font-medium hover:underline disabled:opacity-50"
                  >
                    {t('testPanel.refresh')}
                  </button>
                </div>
              </>
            )}
          </div>
        )}
      </div>
    </div>
  );
};

export default TestOtpPanel;
