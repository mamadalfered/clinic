import { useTranslation } from 'react-i18next';
import { cn } from '@/core/utils/cn';

/** حالت خالی — برچسب پیش‌فرض از کاتالوگ `common` می‌آید. */
export const EmptyState = ({ title, description, action, icon, className }) => {
  const { t } = useTranslation('common');

  return (
    <div className={cn('flex flex-col items-center justify-center px-6 py-12 text-center', className)}>
      <div className="mb-4 flex h-14 w-14 items-center justify-center rounded-2xl bg-surface-2 text-fg-subtle">
        {icon ?? (
          <svg viewBox="0 0 24 24" className="h-7 w-7" fill="none" stroke="currentColor" strokeWidth="1.6">
            <path d="M4 7h16M4 12h10M4 17h7" strokeLinecap="round" />
          </svg>
        )}
      </div>

      <h3 className="text-sm font-bold text-fg">{title ?? t('ui.emptyState.title')}</h3>
      {description && <p className="mt-1 max-w-sm text-xs leading-6 text-fg-muted">{description}</p>}
      {action && <div className="mt-4">{action}</div>}
    </div>
  );
};

/** حالت خطا — عنوان و برچسب تلاش دوباره هم از `common` می‌آیند. */
export const ErrorState = ({ title, message, onRetry, retryLabel, className }) => {
  const { t } = useTranslation('common');

  return (
    <div className={cn('flex flex-col items-center justify-center px-6 py-12 text-center', className)}>
      <div className="mb-4 flex h-14 w-14 items-center justify-center rounded-2xl bg-danger-soft text-danger">
        <svg viewBox="0 0 24 24" className="h-7 w-7" fill="none" stroke="currentColor" strokeWidth="1.8">
          <path d="M12 8v5M12 16.5v.5" strokeLinecap="round" />
          <circle cx="12" cy="12" r="9" />
        </svg>
      </div>

      <h3 className="text-sm font-bold text-fg">{title ?? t('ui.errorState.title')}</h3>
      {message && <p className="mt-1 max-w-md text-xs leading-6 text-fg-muted">{message}</p>}

      {onRetry && (
        <button
          type="button"
          onClick={onRetry}
          className="mt-4 rounded-lg border border-border-strong bg-surface px-3 py-1.5 text-xs font-medium text-fg transition-colors hover:bg-surface-2"
        >
          {retryLabel ?? t('actions.retry')}
        </button>
      )}
    </div>
  );
};
