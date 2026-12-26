/* صفحهٔ «ورود» — برگردان پروتوتایپ HTML (login.html)، مسیر: /login
   جریان دو مرحله‌ای OTP؛ منطق در hooks، اعتبارسنجی در schemas و ورودی کد در
   components/OtpInput است. */
import { useEffect, useState } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { Link, useNavigate } from 'react-router-dom';
import { toast } from '@/core/ui/toast.store';
import { formatNumber } from '@/core/utils/persianNumber';
import { PhoneInput } from '@/shared/ui/PhoneInput';
import { OtpInput } from '@/features/auth/components/OtpInput';
import { TestOtpPanel } from '@/features/auth/components/TestOtpPanel';
import { useRequestOtp, useVerifyOtp } from '@/features/auth/hooks/useAuthFlows';
import { homeForRoles } from '@/core/access/roles';
import { authActions } from '@/core/auth/auth.store';
import { createMobileStepSchema, createOtpStepSchema, firstIssue } from '@/features/auth/schemas/authSchemas';
import { OTP_LENGTH, RESEND_SECONDS } from '@/features/auth/constants';
import { pendingOtp } from '@/core/auth/pendingOtp';

const emptyDigits = (length = OTP_LENGTH) => Array.from({ length }, () => '');

const LoginPage = () => {
  const { t } = useTranslation('auth');
  const [step, setStep] = useState('mobile');
  const [mobile, setMobile] = useState(() => pendingOtp.get());
  const [digits, setDigits] = useState(() => emptyDigits());
  const [codeLength, setCodeLength] = useState(OTP_LENGTH);
  const [countdown, setCountdown] = useState(0);
  const [error, setError] = useState('');
  const [devCode, setDevCode] = useState('');

  const navigate = useNavigate();

  const requestOtp = useRequestOtp();
  const verifyOtp = useVerifyOtp();

  const isBusy = requestOtp.isPending || verifyOtp.isPending;

  useEffect(() => {
    if (countdown <= 0) return undefined;

    const timer = window.setInterval(() => setCountdown((value) => value - 1), 1000);
    return () => window.clearInterval(timer);
  }, [countdown]);

  const requestCode = () => {
    const parsed = createMobileStepSchema(t).safeParse({ mobile });

    if (!parsed.success) {
      setError(firstIssue(parsed));
      return;
    }

    setError('');

    requestOtp.mutate(parsed.data.mobile, {
      onSuccess: (challenge) => {
        setStep('otp');
        setCountdown(RESEND_SECONDS);
        setDevCode(challenge?.devCode ?? '');

        const length = challenge?.codeLength ?? OTP_LENGTH;
        setCodeLength(length);
        setDigits(emptyDigits(length));
        toast.success(t('login.otpSentToast'));
      },
      onError: (requestError) => setError(requestError?.message ?? t('login.sendFailed')),
    });
  };

  /* اگر کد را از پنل تست OTP گرفته‌اید، بدون درخواست کد تازه به مرحلهٔ
     واردکردن کد بروید؛ درخواست تازه، کد پنل را باطل می‌کند. */
  const useExistingCode = () => {
    const parsed = createMobileStepSchema(t).safeParse({ mobile });

    if (!parsed.success) {
      setError(firstIssue(parsed));
      return;
    }

    setError('');
    setStep('otp');
    setCountdown(0);
    setCodeLength(OTP_LENGTH);
    setDigits(emptyDigits(OTP_LENGTH));
  };

  const verifyCode = (code = digits.join('')) => {
    /* ⚠️ OtpInput بعد از رقم آخر خودکار ارسال می‌کند؛ اگر کاربر هم‌زمان
       دکمه را بزند، دو درخواست و «کد مصرف‌شده» می‌گیریم. */
    if (isBusy) return;

    const parsed = createOtpStepSchema(codeLength, t).safeParse({ code });

    if (!parsed.success) {
      setError(firstIssue(parsed));
      return;
    }

    setError('');

    verifyOtp.mutate(
      { mobile, code: parsed.data.code },
      {
        onSuccess: () => {
          /* مقصد نقش‌آگاه: پرسنل → پنل کلینیک، بیمار → «نوبت‌های من».
             خواندن از getState تا مجوز تازهٔ همین نشست (نه snapshot رندر قبلی). */
          navigate(homeForRoles(authActions.hasPermission, authActions.hasRole), { replace: true });
        },
        onError: (verifyError) => setError(verifyError?.message ?? t('login.verifyFailed')),
      },
    );
  };

  const resetMobile = () => {
    setStep('mobile');
    setDigits(emptyDigits(codeLength));
    setError('');
    setDevCode('');
    pendingOtp.clear();
  };

  return (
    <>
      <div className="flex min-h-dvh w-full bg-canvas">
        {/* پنل برند — فقط دسکتاپ */}
        <aside className="hidden w-1/2 shrink-0 flex-col justify-center gap-8 bg-gradient-to-br from-primary via-primary to-primary-hover px-14 py-12 text-on-primary lg:flex xl:w-[55%]">
          <span className="flex items-center gap-3">
            <img src="/assets/logo.svg" alt="کلینیک سلامت" className="h-16 w-16 rounded-2xl bg-white/10 p-1.5" />
            <span className="text-2xl font-extrabold">کلینیک سلامت</span>
          </span>
          <div className="flex flex-col gap-3">
            <h2 className="text-3xl font-extrabold leading-snug">{t('login.brandTitle')}</h2>
            <p className="text-base leading-relaxed text-on-primary/85">{t('login.brandSubtitle')}</p>
          </div>
          <ul className="flex flex-col gap-3 text-sm text-on-primary/90">
            <li className="flex items-center gap-2"><span className="material-symbols-outlined text-[20px]">event_available</span>{t('login.brandPoint1')}</li>
            <li className="flex items-center gap-2"><span className="material-symbols-outlined text-[20px]">badge</span>{t('login.brandPoint2')}</li>
            <li className="flex items-center gap-2"><span className="material-symbols-outlined text-[20px]">receipt_long</span>{t('login.brandPoint3')}</li>
          </ul>
        </aside>

        {/* ستون ورود */}
        <main className="flex flex-1 items-center justify-center px-6 py-10">
          <div className="flex w-full max-w-md flex-col gap-6">
            {step === 'mobile' ? (
              <div id="step-mobile" className="flex flex-col gap-6 animate-fade-in pt-8">
                <div className="flex flex-col items-center text-center gap-4">
                  <img src="/assets/logo.svg" alt="کلینیک سلامت" className="h-20 w-20 rounded-3xl shadow-lg" />
                  <div className="flex flex-col gap-2">
                    <h1 className="text-headline-lg font-bold text-on-surface">{t('login.welcomeTitle')}</h1>
                    <p className="text-body-md text-on-surface-variant">{t('login.welcomeSubtitle')}</p>
                  </div>
                </div>

            <div className="flex flex-col gap-3">
              <PhoneInput
                id="mobileInput"
                defaultValue={mobile}
                defaultCountry="IR"
                onChange={setMobile}
                aria-label={t('login.mobileLabel')}
                invalid={Boolean(error)}
                className="h-16 rounded-2xl border-2 border-outline-variant/30 bg-surface-container-lowest px-2 shadow-sm focus-within:border-primary"
                inputClassName="text-headline-sm font-mono tracking-wider text-on-surface placeholder:text-outline"
                inputProps={{
                  autoComplete: 'tel',
                  onKeyDown: (event) => event.key === 'Enter' && requestCode(),
                }}
              />
              <p className="text-label-sm text-on-surface-variant text-center">{t('login.codeHint')}</p>
              {error && <p role="alert" className="text-label-sm text-error text-center">{error}</p>}
            </div>

            <button
              type="button"
              id="sendOtpBtn"
              onClick={requestCode}
              disabled={isBusy}
              className="h-14 rounded-2xl bg-primary hover:bg-primary-container text-on-primary text-title-md font-bold flex items-center justify-center gap-2 shadow-md transition-all active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed"
            >
              <span className="material-symbols-outlined text-[22px]">{requestOtp.isPending ? 'progress_activity' : 'sms'}</span>
              <span>{requestOtp.isPending ? t('login.sending') : t('login.sendCode')}</span>
            </button>

            <button
              type="button"
              onClick={useExistingCode}
              disabled={isBusy}
              className="text-label-sm text-primary font-medium hover:underline disabled:opacity-50"
            >
              {t('login.haveCode')}
            </button>

            <p className="text-label-sm text-on-surface-variant text-center leading-relaxed">
              <Trans
                i18nKey="login.terms"
                t={t}
                components={{
                  terms: <Link to="/terms" className="text-primary font-medium hover:underline" />,
                  privacy: <Link to="/privacy" className="text-primary font-medium hover:underline" />,
                }}
              />
            </p>

            <Link
              to="/admin-login"
              className="text-label-sm text-on-surface-variant hover:text-primary text-center flex items-center justify-center gap-1"
            >
              <span className="material-symbols-outlined text-[16px]">admin_panel_settings</span>
              <span>{t('login.adminEntry')}</span>
            </Link>
          </div>
        ) : (
          <div id="step-otp" className="flex flex-col gap-6 animate-fade-in pt-8">
            <div className="flex flex-col items-center text-center gap-4">
              <div className="w-20 h-20 rounded-3xl bg-secondary-container flex items-center justify-center shadow-lg">
                <span className="material-symbols-outlined text-on-secondary-container text-[44px]">mark_email_read</span>
              </div>
              <div className="flex flex-col gap-2">
                <h1 className="text-headline-md font-bold text-on-surface">{t('login.otpTitle')}</h1>
                <p className="text-body-md text-on-surface-variant">
                  <Trans
                    i18nKey="login.otpSent"
                    t={t}
                    values={{ digits: formatNumber(codeLength), mobile }}
                    components={{
                      mobile: <span className="font-semibold text-on-surface font-mono" dir="ltr" id="displayMobile" />,
                    }}
                  />
                </p>
              </div>
            </div>

            <OtpInput
              value={digits}
              length={codeLength}
              onChange={setDigits}
              onComplete={verifyCode}
              disabled={isBusy}
            />

            {error && <p role="alert" className="text-label-sm text-error text-center">{error}</p>}

            {devCode && (
              <p className="text-label-sm text-secondary text-center">
                <Trans
                  i18nKey="login.devCode"
                  t={t}
                  values={{ code: devCode }}
                  components={{ code: <span className="font-mono" dir="ltr" /> }}
                />
              </p>
            )}

            <button
              type="button"
              id="verifyOtpBtn"
              onClick={() => verifyCode()}
              disabled={isBusy || digits.join('').length !== OTP_LENGTH}
              className="h-14 rounded-2xl bg-primary hover:bg-primary-container text-on-primary text-title-md font-bold flex items-center justify-center gap-2 shadow-md transition-all active:scale-[0.98] disabled:opacity-50 disabled:cursor-not-allowed"
            >
              <span className="material-symbols-outlined text-[22px]">{verifyOtp.isPending ? 'progress_activity' : 'login'}</span>
              <span>{verifyOtp.isPending ? t('login.verifying') : t('login.verify')}</span>
            </button>

            <div className="flex flex-col items-center gap-3">
              <button
                type="button"
                id="resendBtn"
                onClick={requestCode}
                disabled={countdown > 0 || isBusy}
                className="text-body-sm text-primary font-medium hover:underline disabled:opacity-50 disabled:cursor-not-allowed disabled:no-underline"
              >
                <span>{countdown > 0 ? t('login.resendIn', { count: countdown }) : t('login.resend')}</span>
              </button>
              <button
                type="button"
                onClick={resetMobile}
                className="text-label-sm text-on-surface-variant hover:text-primary transition-colors flex items-center gap-1"
              >
                <span className="material-symbols-outlined text-[16px]">edit</span>
                <span>{t('login.editMobile')}</span>
              </button>
            </div>
          </div>
        )}
          </div>
        </main>
      </div>
      <TestOtpPanel />
    </>
  );
};

export default LoginPage;
