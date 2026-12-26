import { Component } from 'react';
import { useTranslation } from 'react-i18next';
import { env, isDevelopment } from '@/config/env';

/**
 * مرز خطای رندر.
 *
 * ⚠️ React خطای رندر را به بالاترین ErrorBoundary می‌فرستد؛ بدون آن، یک
 * خطای کوچک در یک کامپوننت کل صفحه را سفید می‌کند.
 *
 * ⚠️ i18n: خودِ مرز خطا باید کلاس بماند (React برای آن هوک نمی‌دهد)، پس متن‌ها
 * در یک کامپوننت تابعی جدا با `useTranslation` رندر می‌شوند.
 */

const ErrorFallback = ({ error, onReload }) => {
  const { t } = useTranslation('shell');

  return (
    <div className="flex min-h-dvh items-center justify-center bg-canvas p-6">
      <div className="card w-full max-w-md p-6 text-center">
        <div className="mx-auto mb-4 flex h-12 w-12 items-center justify-center rounded-2xl bg-danger-soft text-danger">
          <svg viewBox="0 0 24 24" className="h-6 w-6" fill="none" stroke="currentColor" strokeWidth="2">
            <path d="M12 8v5M12 16.5v.5" strokeLinecap="round" />
            <circle cx="12" cy="12" r="9" />
          </svg>
        </div>

        <h1 className="text-base font-bold text-fg">{t('errorBoundary.title')}</h1>
        <p className="mt-2 text-xs leading-6 text-fg-muted">{t('errorBoundary.body')}</p>

        <p dir="ltr" className="mt-3 rounded-md bg-surface-2 px-2 py-1.5 font-mono text-[11px] text-fg-muted">
          {env.appName} · {new Date().toISOString()}
        </p>

        {isDevelopment && (
          <pre
            dir="ltr"
            className="mt-3 max-h-40 overflow-auto rounded-md bg-surface-2 p-2 text-start text-[10px] leading-5 text-danger"
          >
            {String(error?.stack ?? error)}
          </pre>
        )}

        <button
          type="button"
          onClick={onReload}
          className="mt-5 w-full rounded-lg bg-primary px-4 py-2 text-sm font-medium text-primary-fg transition-colors hover:bg-primary-hover"
        >
          {t('errorBoundary.reload')}
        </button>
      </div>
    </div>
  );
};

export class ErrorBoundary extends Component {
  constructor(props) {
    super(props);
    this.state = { error: null };
  }

  static getDerivedStateFromError(error) {
    return { error };
  }

  componentDidCatch(error, info) {
    // در تولید، این‌جا به سرویس پایش خطا (Sentry/... ) بفرست.
    console.error('[render error]', error, info?.componentStack);
  }

  /* ⚠️ با تغییر مسیر (ناوبری کلاینتی مثل Back) مرز باید خودش را ریست کند.
     وگرنه چون بالای روتر نصب است، یک خطای موقت در یک صفحه باعث می‌شود
     حالت خطا تا رفرش کامل بماند و برگشتن به صفحهٔ سالم هم خطا نشان دهد. */
  componentDidUpdate(prevProps) {
    if (this.state.error && prevProps.resetKey !== this.props.resetKey) {
      this.setState({ error: null });
    }
  }

  handleReload = () => {
    window.location.reload();
  };

  render() {
    const { error } = this.state;

    if (!error) return this.props.children;

    return <ErrorFallback error={error} onReload={this.handleReload} />;
  }
}
