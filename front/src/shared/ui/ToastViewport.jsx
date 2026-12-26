import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';
import { useToastStore } from '@/core/ui/toast.store';
import { cn } from '@/core/utils/cn';

const TONES = {
  success: {
    wrapper: 'border-success/30 bg-success-soft text-success',
    icon: (
      <path d="m5 12 4.5 4.5L19 7" strokeLinecap="round" strokeLinejoin="round" />
    ),
  },
  error: {
    wrapper: 'border-danger/30 bg-danger-soft text-danger',
    icon: <path d="M12 8v5M12 16.5v.5" strokeLinecap="round" />,
  },
  warning: {
    wrapper: 'border-warning/30 bg-warning-soft text-warning',
    icon: <path d="M12 9v4M12 16.5v.5M10.3 4.3 2.8 17a2 2 0 0 0 1.7 3h15a2 2 0 0 0 1.7-3L13.7 4.3a2 2 0 0 0-3.4 0Z" strokeLinejoin="round" />,
  },
  info: {
    wrapper: 'border-info/30 bg-info-soft text-info',
    icon: <path d="M12 11v5M12 7.5v.5M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0Z" strokeLinecap="round" />,
  },
};

/**
 * محل نمایش Toastها.
 * ⚠️ aria-live="polite" برای موفقیت و role="alert" برای خطا، تا صفحه‌خوان
 * خطا را فوراً بخواند ولی پیام موفقیت میان حرف کاربر نپرد.
 */
export const ToastViewport = () => {
  const toasts = useToastStore((state) => state.toasts);
  const dismiss = useToastStore((state) => state.dismiss);
  const { t } = useTranslation('common');

  // اگر مسیر عوض شد، اعلان‌های بازمانده پاک شوند.
  useEffect(() => () => useToastStore.getState().clear(), []);

  if (!toasts.length) return null;

  return (
    <div className="pointer-events-none fixed inset-x-0 bottom-0 z-[60] flex flex-col items-center gap-2 p-4 sm:items-start">
      {toasts.map((item) => {
        const tone = TONES[item.type] ?? TONES.info;

        return (
          <div
            key={item.id}
            role={item.type === 'error' ? 'alert' : 'status'}
            aria-live={item.type === 'error' ? 'assertive' : 'polite'}
            className={cn(
              'pointer-events-auto animate-in flex w-full max-w-sm items-start gap-3 rounded-xl border px-4 py-3 shadow-pop',
              tone.wrapper,
            )}
          >
            <svg viewBox="0 0 24 24" className="mt-0.5 h-5 w-5 shrink-0" fill="none" stroke="currentColor" strokeWidth="2">
              {tone.icon}
            </svg>

            <div className="min-w-0 flex-1">
              {item.title && <p className="text-xs font-bold">{item.title}</p>}
              <p className="text-xs leading-5">{item.message}</p>
            </div>

            <button
              type="button"
              onClick={() => dismiss(item.id)}
              aria-label={t('ui.toast.dismiss')}
              className="rounded p-0.5 opacity-70 transition-opacity hover:opacity-100"
            >
              <svg viewBox="0 0 24 24" className="h-4 w-4" fill="none" stroke="currentColor" strokeWidth="2">
                <path d="M18 6 6 18M6 6l12 12" strokeLinecap="round" />
              </svg>
            </button>
          </div>
        );
      })}
    </div>
  );
};
