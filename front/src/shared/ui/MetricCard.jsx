import { cn } from '@/core/utils/cn';
import { Card } from '@/shared/ui/Card';
import { Sparkline } from '@/shared/ui/Sparkline';

/**
 * کارت شاخص (KPI) — طبق ترندهای داشبورد ۲۰۲۶: سلسله‌مراتب بصری (عدد بزرگ)،
 * آیکون معنایی (نه فقط رنگ)، نوار تأکید، روند در یک نگاه (sparkline)،
 * و جای delta/hint برای زمینه.
 */
const TONE = {
  primary: { chip: 'bg-primary-soft text-primary', bar: 'bg-primary', spark: 'text-primary' },
  success: { chip: 'bg-success-soft text-success', bar: 'bg-success', spark: 'text-success' },
  warning: { chip: 'bg-warning-soft text-warning', bar: 'bg-warning', spark: 'text-warning' },
  danger: { chip: 'bg-danger-soft text-danger', bar: 'bg-danger', spark: 'text-danger' },
  neutral: { chip: 'bg-surface-2 text-fg-muted', bar: 'bg-border-strong', spark: 'text-fg-subtle' },
};

export const MetricCard = ({ icon, label, value, tone = 'primary', hint, delta, deltaTone = 'success', spark, className }) => {
  const t = TONE[tone] ?? TONE.primary;
  return (
    <Card className={cn('card-interactive relative overflow-hidden p-4', className)}>
      <span aria-hidden="true" className={cn('absolute inset-x-0 top-0 h-1', t.bar)} />
      <div className="flex items-center gap-3">
        <span className={cn('flex h-11 w-11 shrink-0 items-center justify-center rounded-xl', t.chip)}>
          <span className="material-symbols-outlined text-[24px]">{icon}</span>
        </span>
        <div className="min-w-0 flex-1">
          <p className="truncate text-xs font-medium text-fg-muted">{label}</p>
          <p className="mt-0.5 text-2xl font-extrabold leading-none tabular-nums text-fg">{value}</p>
        </div>
        {delta != null && (
          <span
            className={cn(
              'flex shrink-0 items-center gap-0.5 rounded-full px-2 py-0.5 text-xs font-bold',
              deltaTone === 'danger' ? 'bg-danger-soft text-danger' : 'bg-success-soft text-success',
            )}
          >
            <span className="material-symbols-outlined text-[14px]">
              {deltaTone === 'danger' ? 'trending_down' : 'trending_up'}
            </span>
            {delta}
          </span>
        )}
      </div>
      {spark && spark.length > 1 && (
        <div className={cn('-mx-1 mt-2.5', t.spark)}>
          <Sparkline values={spark} height={34} />
        </div>
      )}
      {hint && <p className="mt-2.5 text-[11px] leading-4 text-fg-subtle">{hint}</p>}
    </Card>
  );
};
