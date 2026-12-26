import { useEffect, useId, useRef } from 'react';
import { createPortal } from 'react-dom';
import { useTranslation } from 'react-i18next';
import { cn } from '@/core/utils/cn';

const SIZES = {
  sm: 'sm:max-w-sm',
  md: 'sm:max-w-lg',
  lg: 'sm:max-w-2xl',
};

/**
 * پنجرهٔ مودال.
 *
 * ⚠️ نکات دسترسی‌پذیری که رعایت شده‌اند:
 *  • role="dialog" و aria-modal
 *  • بستن با Escape
 *  • قفل اسکرول پس‌زمینه
 *  • بازگشت فوکوس به عنصر قبلی
 * ⚠️ Focus trap کامل پیاده نشده؛ برای فرم‌های حساس، کتابخانهٔ اختصاصی
 * (مثل Radix) را در پروژهٔ واقعی جایگزین کن.
 *
 * ⚠️ افکت چرخهٔ عمر فقط به `open` وابسته است و `onClose` از طریق ref خوانده
 * می‌شود. اگر `onClose` در وابستگی‌ها بیاید، هر رندر والد (مثلاً هر حرفی که در
 * فرم تایپ می‌شود) افکت را دوباره اجرا می‌کند، cleanup فوکوس را به عنصر قبلی
 * برمی‌گرداند و کاربر پس از هر کاراکتر از فیلد بیرون می‌افتد.
 */
export const Modal = ({
  open,
  onClose,
  title,
  description,
  children,
  footer,
  size = 'md',
  closeOnBackdrop = true,
}) => {
  const titleId = useId();
  const { t } = useTranslation('common');

  const onCloseRef = useRef(onClose);

  useEffect(() => {
    onCloseRef.current = onClose;
  }, [onClose]);

  useEffect(() => {
    if (!open) return undefined;

    const previousActive = document.activeElement;
    const onKeyDown = (event) => {
      if (event.key === 'Escape') onCloseRef.current?.();
    };

    document.addEventListener('keydown', onKeyDown);
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    return () => {
      document.removeEventListener('keydown', onKeyDown);
      document.body.style.overflow = previousOverflow;
      previousActive?.focus?.();
    };
  }, [open]);

  if (!open) return null;

  return createPortal(
    <div className="fixed inset-0 z-50 flex items-end justify-center p-0 sm:items-center sm:p-4">
      <button
        type="button"
        aria-label={t('ui.modal.close')}
        tabIndex={-1}
        className="absolute inset-0 cursor-default bg-[var(--overlay)] backdrop-blur-[2px]"
        onClick={closeOnBackdrop ? onClose : undefined}
      />

      <div
        role="dialog"
        aria-modal="true"
        aria-labelledby={title ? titleId : undefined}
        className={cn(
          'animate-pop relative max-h-[92dvh] w-full overflow-y-auto rounded-t-2xl border border-border bg-surface shadow-pop',
          'sm:rounded-2xl',
          SIZES[size] ?? SIZES.md,
        )}
      >
        {(title || onClose) && (
          <div className="flex items-start justify-between gap-4 border-b border-border px-5 py-4">
            <div className="min-w-0">
              {title && (
                <h2 id={titleId} className="text-base font-bold text-fg">
                  {title}
                </h2>
              )}
              {description && <p className="mt-1 text-xs leading-5 text-fg-muted">{description}</p>}
            </div>

            <button
              type="button"
              onClick={onClose}
              className="rounded-md p-1 text-fg-subtle transition-colors hover:bg-surface-2 hover:text-fg"
              aria-label={t('ui.modal.closeWindow')}
            >
              <svg viewBox="0 0 24 24" className="h-5 w-5" fill="none" stroke="currentColor" strokeWidth="2">
                <path d="M18 6 6 18M6 6l12 12" strokeLinecap="round" />
              </svg>
            </button>
          </div>
        )}

        <div className="px-5 py-4">{children}</div>

        {footer && <div className="flex flex-wrap justify-end gap-2 border-t border-border px-5 py-3">{footer}</div>}
      </div>
    </div>,
    document.body,
  );
};
