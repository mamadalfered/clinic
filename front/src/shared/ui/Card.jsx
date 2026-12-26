import { cn } from '@/core/utils/cn';

export const Card = ({ as: Component = 'section', className, children, ...props }) => (
  <Component className={cn('card', className)} {...props}>
    {children}
  </Component>
);

export const CardHeader = ({ title, description, action, className }) => (
  <div className={cn('flex flex-wrap items-start justify-between gap-3 border-b border-border px-4 py-3 sm:px-5', className)}>
    <div className="min-w-0">
      <h2 className="text-sm font-bold text-fg">{title}</h2>
      {description && <p className="mt-1 text-xs leading-5 text-fg-muted">{description}</p>}
    </div>
    {action && <div className="shrink-0">{action}</div>}
  </div>
);

export const CardBody = ({ className, children }) => (
  <div className={cn('p-4 sm:p-5', className)}>{children}</div>
);

export const CardFooter = ({ className, children }) => (
  <div className={cn('flex flex-wrap items-center justify-between gap-3 border-t border-border px-4 py-3 sm:px-5', className)}>
    {children}
  </div>
);
