import { cn } from '@/core/utils/cn';

/**
 * پوشش فیلد فرم: برچسب، ستارهٔ الزامی، پیام خطا و راهنما.
 *
 * ⚠️ htmlFor باید با id ورودی یکی باشد؛ بدون آن کلیک روی برچسب فوکوس
 * نمی‌دهد و صفحه‌خوان رابطهٔ برچسب و فیلد را نمی‌فهمد.
 */
export const Field = ({
  label,
  htmlFor,
  required = false,
  error,
  hint,
  children,
  className,
}) => (
  <div className={cn('space-y-1.5', className)}>
    {label && (
      <label htmlFor={htmlFor} className="flex items-center gap-1 text-xs font-medium text-fg">
        {label}
        {required && (
          <span className="text-danger" aria-hidden="true">
            *
          </span>
        )}
      </label>
    )}

    {children}

    {error ? (
      <p role="alert" className="text-[11px] leading-5 text-danger">
        {error}
      </p>
    ) : hint ? (
      <p className="text-[11px] leading-5 text-fg-subtle">{hint}</p>
    ) : null}
  </div>
);
