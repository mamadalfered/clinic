import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { Link, useNavigate } from 'react-router-dom';
import { homeForRoles } from '@/core/access/roles';
import { usePasswordLogin } from '@/features/auth/hooks/useAuthFlows';
import { createPasswordLoginSchema, firstIssue } from '@/features/auth/schemas/authSchemas';

/**
 * ورود بوت‌استرپ مدیر با ایمیل/رمز.
 *
 * ⚠️ مخصوص حساب مدیریت/پشتیبان است؛ کاربران عادی OTP دارند و رمز ندارند.
 * این مسیر فقط UI است — سرور همان اعتبارسنجی رمز را مستقل انجام می‌دهد.
 */
const AdminLoginPage = () => {
  const { t } = useTranslation('auth');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');

  const navigate = useNavigate();
  const login = usePasswordLogin();

  const submit = (event) => {
    event.preventDefault();
    if (login.isPending) return;

    const parsed = createPasswordLoginSchema(t).safeParse({ email, password });

    if (!parsed.success) {
      setError(firstIssue(parsed));
      return;
    }

    setError('');

    login.mutate(parsed.data, {
      onSuccess: () => {
        /* تنها پنل این پروژه کلینیک است؛ مجوز `care.read` ورود را کنترل می‌کند. */
        navigate(homeForRoles(), { replace: true });
      },
      onError: (loginError) => setError(loginError?.message ?? t('admin.signInFailed')),
    });
  };

  return (
    <div className="flex flex-col w-full max-w-md mx-auto px-6">
      <div className="flex flex-col gap-6 animate-fade-in pt-8">
        <div className="flex flex-col items-center text-center gap-4">
          <div className="w-20 h-20 rounded-3xl bg-secondary-container flex items-center justify-center shadow-lg">
            <span className="material-symbols-outlined text-on-secondary-container text-[44px]">
              admin_panel_settings
            </span>
          </div>
          <div className="flex flex-col gap-2">
            <h1 className="text-headline-md font-bold text-on-surface">{t('admin.title')}</h1>
            <p className="text-body-md text-on-surface-variant">{t('admin.subtitle')}</p>
          </div>
        </div>

        <form onSubmit={submit} className="flex flex-col gap-3">
          <label className="flex flex-col gap-1.5">
            <span className="text-label-sm text-on-surface-variant">{t('admin.emailLabel')}</span>
            <span className="flex items-center h-14 px-5 bg-surface-container-lowest rounded-2xl border-2 border-outline-variant/30 focus-within:border-primary transition-all shadow-sm">
              <span className="material-symbols-outlined text-[22px] text-primary ml-3">mail</span>
              <input
                type="email"
                dir="ltr"
                autoComplete="username"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                aria-label={t('admin.emailLabel')}
                className="flex-1 bg-transparent outline-none text-body-md text-on-surface placeholder:text-outline text-left"
              />
            </span>
          </label>

          <label className="flex flex-col gap-1.5">
            <span className="text-label-sm text-on-surface-variant">{t('admin.passwordLabel')}</span>
            <span className="flex items-center h-14 px-5 bg-surface-container-lowest rounded-2xl border-2 border-outline-variant/30 focus-within:border-primary transition-all shadow-sm">
              <span className="material-symbols-outlined text-[22px] text-primary ml-3">lock</span>
              <input
                type="password"
                dir="ltr"
                autoComplete="current-password"
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                aria-label={t('admin.passwordLabel')}
                className="flex-1 bg-transparent outline-none text-body-md text-on-surface placeholder:text-outline text-left"
              />
            </span>
          </label>

          {error && (
            <p role="alert" className="text-label-sm text-error text-center">
              {error}
            </p>
          )}

          <button
            type="submit"
            disabled={login.isPending}
            className="h-14 rounded-2xl bg-primary hover:bg-primary-container text-on-primary text-title-md font-bold flex items-center justify-center gap-2 shadow-md transition-all active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed"
          >
            <span className="material-symbols-outlined text-[22px]">
              {login.isPending ? 'progress_activity' : 'login'}
            </span>
            <span>{login.isPending ? t('admin.signingIn') : t('admin.signIn')}</span>
          </button>
        </form>

        <Link
          to="/login"
          className="text-label-sm text-on-surface-variant hover:text-primary text-center flex items-center justify-center gap-1"
        >
          <span className="material-symbols-outlined text-[16px] icon-mirror">arrow_forward</span>
          <span>{t('admin.backToMobile')}</span>
        </Link>
      </div>
    </div>
  );
};

export default AdminLoginPage;
