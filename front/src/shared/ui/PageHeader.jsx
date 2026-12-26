import { cn } from '@/core/utils/cn';

export const PageHeader = ({ title, description, actions, className, eyebrow }) => (
  <header className={cn('mb-5 flex flex-wrap items-end justify-between gap-4', className)}>
    <div className="min-w-0">
      {eyebrow && (
        <p className="mb-1 text-[11px] font-medium uppercase tracking-wide text-primary">{eyebrow}</p>
      )}
      <h1 className="text-xl font-bold text-fg sm:text-2xl">{title}</h1>
      {description && <p className="mt-1 max-w-2xl text-sm leading-6 text-fg-muted">{description}</p>}
    </div>

    {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
  </header>
);
