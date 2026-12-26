/* داشبورد گزارش مدیریتی — مسیر: /clinic/reports.
   کارت‌های آماری، روند درآمد و عملکرد پزشکان روی بازهٔ شمسی.
   ⚠️ باید export داشته باشد چون در AppRouter با lazy() بارگذاری می‌شود. */
import { useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { JalaliDateInput } from '@/shared/ui/JalaliDateInput';
import { jalaliToGregorian, gregorianToJalaliString } from '@/core/utils/jalali';
import { formatJalali } from '@/core/utils/date';
import { PageHeader } from '@/shared/ui/PageHeader';
import { Card, CardHeader, CardBody } from '@/shared/ui/Card';
import { MetricCard } from '@/shared/ui/MetricCard';
import { Sparkline } from '@/shared/ui/Sparkline';
import {
  useDashboard,
  useDoctorPerformance,
  useRevenueTrend,
} from '../hooks/useCare';

const toIso = (jalali) => {
  const g = jalaliToGregorian(jalali);
  return g ? g.toISOString() : undefined;
};

const money = (value) => new Intl.NumberFormat('fa-IR').format(Math.round(Number(value) || 0));

const defaultRange = () => ({
  from: gregorianToJalaliString(new Date(Date.now() - 30 * 86400000)),
  to: gregorianToJalaliString(new Date()),
});

/* میان‌بُرد مدیر به بخش‌های پنل — برچسب از نام‌فضای shell می‌آید (dada درون‌خطی نیست). */
const QUICK_ACTIONS = [
  { href: '/clinic/appointments', icon: 'calendar_month', labelKey: 'nav.clinicAppointments' },
  { href: '/clinic/queue', icon: 'format_list_numbered', labelKey: 'nav.clinicQueue' },
  { href: '/clinic/patients', icon: 'group', labelKey: 'nav.clinicPatients' },
  { href: '/clinic/billing', icon: 'receipt_long', labelKey: 'nav.clinicBilling' },
  { href: '/clinic/doctors', icon: 'local_hospital', labelKey: 'nav.clinicDoctors' },
  { href: '/clinic/specialties', icon: 'category', labelKey: 'nav.clinicSpecialties' },
];

export default function ReportsPage() {
  const { t } = useTranslation('care');
  const { t: ts } = useTranslation('shell');
  const [range, setRange] = useState(defaultRange);

  const params = useMemo(() => ({ fromUtc: toIso(range.from), toUtc: toIso(range.to) }), [range]);

  const dashboard = useDashboard(params);
  const revenue = useRevenueTrend(params);
  const doctors = useDoctorPerformance(params);

  const d = dashboard.data;
  const trend = Array.isArray(revenue.data) ? revenue.data : [];
  const sparkSeries = trend.map((p) => Number(p.amount) || 0);
  const peakPoint = trend.reduce((best, p) => ((Number(p.amount) || 0) > (Number(best?.amount) || 0) ? p : best), trend[0]);
  const perf = Array.isArray(doctors.data) ? doctors.data : [];

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-5 p-4 md:p-6 lg:p-8">
      <PageHeader
        eyebrow={t('reports.eyebrow')}
        title={t('reports.title')}
        description={t('reports.subtitle')}
        actions={
          <Card className="flex items-end gap-2 p-2">
            <div className="flex flex-col gap-1">
              <span className="px-1 text-[11px] font-medium text-fg-muted">{t('reports.from')}</span>
              <JalaliDateInput value={range.from} onChange={(value) => setRange((p) => ({ ...p, from: value }))} className="min-w-40" />
            </div>
            <div className="flex flex-col gap-1">
              <span className="px-1 text-[11px] font-medium text-fg-muted">{t('reports.to')}</span>
              <JalaliDateInput value={range.to} onChange={(value) => setRange((p) => ({ ...p, to: value }))} className="min-w-40" />
            </div>
          </Card>
        }
      />

      <section aria-label={t('reports.title')}>
        <div className="grid grid-cols-3 gap-2 sm:grid-cols-6">
          {QUICK_ACTIONS.map((action) => (
            <Link
              key={action.href}
              to={action.href}
              className="card-interactive card flex flex-col items-center gap-1.5 p-3 text-center"
            >
              <span className="flex h-10 w-10 items-center justify-center rounded-xl bg-primary-soft text-primary">
                <span className="material-symbols-outlined text-[22px]">{action.icon}</span>
              </span>
              <span className="line-clamp-2 text-[11px] font-medium text-fg-muted">{ts(action.labelKey)}</span>
            </Link>
          ))}
        </div>
      </section>

      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <MetricCard icon="event" label={t('reports.appointments')} value={money(d?.totalAppointments ?? 0)} tone="neutral" />
        <MetricCard icon="task_alt" label={t('reports.completed')} value={money(d?.completed ?? 0)} tone="success" />
        <MetricCard icon="person_off" label={t('reports.noShow')} value={money(d?.noShow ?? 0)} tone="danger" />
        <MetricCard icon="groups" label={t('reports.patients')} value={money(d?.patients ?? 0)} tone="primary" />
        <MetricCard icon="payments" label={t('reports.revenue')} value={money(d?.revenue ?? 0)} tone="primary" spark={sparkSeries} />
        <MetricCard icon="receipt_long" label={t('reports.expenses')} value={money(d?.expenses ?? 0)} tone="warning" />
        <MetricCard
          icon="account_balance_wallet"
          label={t('reports.net')}
          value={money(d?.net ?? 0)}
          tone={Number(d?.net) >= 0 ? 'success' : 'danger'}
        />
        <MetricCard icon="cancel" label={t('reports.cancelled')} value={money(d?.cancelled ?? 0)} tone="neutral" />
      </div>

      <Card className="overflow-hidden">
        <CardHeader
          title={t('reports.revenueTrend')}
          description={trend.length ? t('reports.trendHint') : undefined}
          action={
            trend.length > 0 && (
              <div className="text-left">
                <p className="text-[11px] text-fg-muted">{t('reports.peak')}</p>
                <p className="text-sm font-bold text-fg tabular-nums">
                  {money(peakPoint?.amount ?? 0)}
                  <span className="mr-1 text-xs font-normal text-fg-subtle">
                    {peakPoint ? formatJalali(peakPoint.day) : ''}
                  </span>
                </p>
              </div>
            )
          }
        />
        <CardBody>
          {trend.length === 0 ? (
            <p className="py-8 text-center text-sm text-fg-muted">{t('reports.noData')}</p>
          ) : (
            <div className="flex flex-col gap-4">
              <div className="text-primary">
                <Sparkline values={sparkSeries} height={120} strokeWidth={2.5} />
              </div>
              <div className="flex items-center justify-between text-[11px] text-fg-subtle">
                <span className="tabular-nums">{formatJalali(trend[0].day)}</span>
                <span className="tabular-nums">{formatJalali(trend[trend.length - 1].day)}</span>
              </div>
              <div className="grid grid-cols-2 gap-3 border-t border-border pt-4 sm:grid-cols-4">
                <div>
                  <p className="text-[11px] text-fg-muted">{t('reports.total')}</p>
                  <p className="text-sm font-bold text-fg tabular-nums">{money(d?.revenue ?? 0)}</p>
                </div>
                <div>
                  <p className="text-[11px] text-fg-muted">{t('reports.avgPerDay')}</p>
                  <p className="text-sm font-bold text-fg tabular-nums">
                    {money(sparkSeries.reduce((a, b) => a + b, 0) / (sparkSeries.length || 1))}
                  </p>
                </div>
                <div>
                  <p className="text-[11px] text-fg-muted">{t('reports.days')}</p>
                  <p className="text-sm font-bold text-fg tabular-nums">{money(trend.length)}</p>
                </div>
                <div>
                  <p className="text-[11px] text-fg-muted">{t('reports.lastDay')}</p>
                  <p className="text-sm font-bold text-primary tabular-nums">
                    {money(sparkSeries[sparkSeries.length - 1] ?? 0)}
                  </p>
                </div>
              </div>
            </div>
          )}
        </CardBody>
      </Card>

      <Card className="overflow-hidden">
        <CardHeader title={t('reports.doctorPerf')} />
        <CardBody className="p-0">
          {perf.length === 0 ? (
            <p className="py-6 text-center text-sm text-fg-muted">{t('reports.noData')}</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-sm">
                <thead>
                  <tr className="border-b border-border bg-surface-2/60 text-fg-muted">
                    <th className="px-4 py-2.5 text-start text-xs font-semibold">{t('reports.doctor')}</th>
                    <th className="px-4 py-2.5 text-end text-xs font-semibold">{t('reports.appointments')}</th>
                    <th className="px-4 py-2.5 text-end text-xs font-semibold">{t('reports.completed')}</th>
                    <th className="px-4 py-2.5 text-end text-xs font-semibold">{t('reports.noShow')}</th>
                    <th className="px-4 py-2.5 text-end text-xs font-semibold">{t('reports.revenue')}</th>
                  </tr>
                </thead>
                <tbody>
                  {perf.map((row) => (
                    <tr key={row.doctorId} className="border-b border-border/70 last:border-0">
                      <td className="px-4 py-3 font-semibold text-fg">{row.doctorName || '—'}</td>
                      <td className="px-4 py-3 text-end tabular-nums">{money(row.appointments)}</td>
                      <td className="px-4 py-3 text-end tabular-nums text-success">{money(row.completed)}</td>
                      <td className="px-4 py-3 text-end tabular-nums text-danger">{money(row.noShow)}</td>
                      <td className="px-4 py-3 text-end tabular-nums font-bold">{money(row.revenue)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </CardBody>
      </Card>
    </div>
  );
}
