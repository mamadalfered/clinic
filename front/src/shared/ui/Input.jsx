import { forwardRef } from 'react';
import { cn } from '@/core/utils/cn';

const baseClass =
  'w-full rounded-lg border bg-surface px-3 py-2 text-sm text-fg placeholder:text-fg-subtle ' +
  'transition-colors outline-none ' +
  'focus:border-primary focus:ring-2 focus:ring-primary/15 ' +
  'disabled:cursor-not-allowed disabled:bg-surface-2 disabled:text-fg-muted ' +
  'aria-[invalid=true]:border-danger aria-[invalid=true]:focus:ring-danger/20';

export const Input = forwardRef(function Input({ className, invalid, ...props }, ref) {
  return (
    <input
      ref={ref}
      aria-invalid={invalid || undefined}
      className={cn(baseClass, 'h-10 border-border-strong', className)}
      {...props}
    />
  );
});

export const Textarea = forwardRef(function Textarea({ className, invalid, rows = 4, ...props }, ref) {
  return (
    <textarea
      ref={ref}
      rows={rows}
      aria-invalid={invalid || undefined}
      className={cn(baseClass, 'resize-y border-border-strong', className)}
      {...props}
    />
  );
});

export const Select = forwardRef(function Select({ className, invalid, children, ...props }, ref) {
  return (
    <select
      ref={ref}
      aria-invalid={invalid || undefined}
      className={cn(baseClass, 'h-10 border-border-strong', className)}
      {...props}
    >
      {children}
    </select>
  );
});
