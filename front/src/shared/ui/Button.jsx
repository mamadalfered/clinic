import { forwardRef } from 'react';
import { cn } from '@/core/utils/cn';
import { Spinner } from '@/shared/ui/Spinner';

const VARIANTS = {
  primary:
    'bg-primary text-primary-fg hover:bg-primary-hover shadow-sm active:translate-y-px',
  secondary:
    'bg-surface-2 text-fg border border-border-strong hover:bg-surface-3',
  outline:
    'bg-transparent text-fg border border-border-strong hover:bg-surface-2',
  ghost:
    'bg-transparent text-fg-muted hover:bg-surface-2 hover:text-fg',
  danger:
    'bg-danger text-white hover:bg-danger-hover shadow-sm',
  'danger-ghost':
    'bg-transparent text-danger hover:bg-danger-soft',
};

const SIZES = {
  sm: 'h-8 px-3 text-xs gap-1.5',
  md: 'h-10 px-4 text-sm gap-2',
  lg: 'h-11 px-5 text-sm gap-2',
  icon: 'h-9 w-9 p-0',
};

/**
 * دکمهٔ پایه.
 *
 * ⚠️ `type="button"` پیش‌فرض است؛ اگر داخل فرم دکمهٔ ارسال می‌خواهی،
 * صریحاً `type="submit"` بده. دکمهٔ بدون type در HTML رفتار submit دارد و
 * این یکی از رایج‌ترین باگ‌های فرم است.
 */
export const Button = forwardRef(function Button(
  {
    variant = 'primary',
    size = 'md',
    loading = false,
    disabled = false,
    className,
    children,
    type = 'button',
    ...props
  },
  ref,
) {
  return (
    <button
      ref={ref}
      type={type}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      className={cn(
        'inline-flex select-none items-center justify-center rounded-lg font-medium transition-colors',
        'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-offset-2 focus-visible:ring-offset-canvas',
        'disabled:pointer-events-none disabled:opacity-50',
        VARIANTS[variant] ?? VARIANTS.primary,
        SIZES[size] ?? SIZES.md,
        className,
      )}
      {...props}
    >
      {loading && <Spinner size="xs" />}
      {children}
    </button>
  );
});
