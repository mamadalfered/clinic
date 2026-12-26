/* صفحهٔ «نوبت‌ها» — مسیر: /clinic/appointments.
   محیط کاری منشی: نوار آمار + فرم ثبت نوبت حضوری (WalkInBookingForm) + جدول
   نوبت‌ها با لغو (تأییدیه). مجوز: care.read / care.write. */
import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/core/auth/useAuth';
import { PERMISSIONS } from '@/core/access/permissions';
import { formatJalali, parseDateValue } from '@/core/utils/date';
import { formatNumber } from '@/core/utils/persianNumber';
import { PageHeader } from '@/shared/ui/PageHeader';
import { Card, CardHeader } from '@/shared/ui/Card';
import { DataTable } from '@/shared/ui/DataTable';
import { Badge } from '@/shared/ui/Badge';
import { Button } from '@/shared/ui/Button';
import { MetricCard } from '@/shared/ui/MetricCard';
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog';
import { SearchInput } from '@/shared/ui/SearchInput';
import { filterByQuery } from '@/core/utils/search';
import { useDebounce } from '@/core/utils/useDebounce';
import { WalkInBookingForm } from '../components/WalkInBookingForm';
import { RescheduleDialog } from '../components/RescheduleDialog';
import { useAppointments, useAppointmentsTrend, useCancelAppointment, useDoctors, useServices } from '../hooks/useCare';

const STATUS_TONE = {
  completed: 'success',
  cancelled: 'danger',
  noShow: 'warning',
  pendingPayment: 'warning',
  checkedIn: 'primary',
  called: 'primary',
  scheduled: 'info',
  confirmed: 'info',
};

const isSameDay = (iso, day) => {
  const d = parseDateValue(iso);
  return !!d && d.getFullYear() === day.getFullYear() && d.getMonth() === day.getMonth() && d.getDate() === day.getDate();
};

export default function CareAppointmentsPage() {
  const { t } = useTranslation('care');
  const { hasPermission } = useAuth();
  const canWrite = hasPermission(PERMISSIONS.CARE_WRITE);

  const [scope, setScope] = useState('week');
  const [cancelId, setCancelId] = useState(null);
  const [rescheduleFor, setRescheduleFor] = useState(null);
  const [query, setQuery] = useState('');
  const debounced = useDebounce(query);

  const today = useMemo(() => {
    const d = new Date();
    d.setHours(0, 0, 0, 0);
    return d;
  }, []);

  /* ⚠️ بازه با ساعت مرورگر ساخته و به UTC داده می‌شود؛ سرور تاریخ محلی را حدس نمی‌زند. */
  const range = useMemo(() => {
    const to = new Date(today);
    to.setDate(to.getDate() + (scope === 'today' ? 1 : 7));
    return { fromUtc: today.toISOString(), toUtc: to.toISOString() };
  }, [today, scope]);

  const appointmentsQuery = useAppointments(range);
  const doctorsQuery = useDoctors({ onlyActive: true });
  const servicesQuery = useServices({ onlyActive: true });
  const cancelAppointment = useCancelAppointment();

  /* روند ۱۴ روزه برای sparkline کارت‌های آماری (جدا از بازهٔ جدول). */
  const trendRange = useMemo(() => {
    const from = new Date(today);
    from.setDate(from.getDate() - 13);
    const to = new Date(today);
    to.setDate(to.getDate() + 1);
    return { fromUtc: from.toISOString(), toUtc: to.toISOString() };
  }, [today]);
  const appointmentsTrend = useAppointmentsTrend(trendRange);
  const trend = appointmentsTrend.data ?? [];

  const all = appointmentsQuery.data ?? [];
  const doctors = doctorsQuery.data ?? [];
  const services = servicesQuery.data ?? [];
  const baseRows = scope === 'today' ? all.filter((a) => isSameDay(a.startAtUtc, today)) : all;
  const rows = filterByQuery(baseRows, ['patientName', 'patientMobile', 'doctorName', 'status'], debounced);
  const updatedAt = appointmentsQuery.dataUpdatedAt
    ? new Date(appointmentsQuery.dataUpdatedAt).toLocaleTimeString('fa-IR', { hour: '2-digit', minute: '2-digit' })
    : '';

  const stats = useMemo(
    () => ({
      today: all.filter((a) => isSameDay(a.startAtUtc, today)).length,
      pending: all.filter((a) => a.status === 'pendingPayment').length,
      completed: all.filter((a) => a.status === 'completed').length,
      cancelled: all.filter((a) => a.status === 'cancelled' || a.status === 'noShow').length,
    }),
    [all, today],
  );

  const confirmCancel = async () => {
    if (!cancelId) return;
    try {
      await cancelAppointment.mutateAsync({ id: cancelId, reason: null });
    } finally {
      setCancelId(null);
    }
  };

  const columns = [
    {
      key: 'when',
      header: t('appointments.when'),
      render: (row) => (
        <div className="whitespace-nowrap">
          <span className="block font-semibold text-fg">{formatJalali(row.startAtUtc)}</span>
          <span className="text-xs text-fg-muted">
            {parseDateValue(row.startAtUtc)?.toLocaleTimeString('fa-IR', { hour: '2-digit', minute: '2-digit' })}
          </span>
        </div>
      ),
    },
    {
      key: 'patient',
      header: t('appointments.patientName'),
      render: (row) => (
        <div className="min-w-0">
          <span className="block truncate font-medium text-fg">{row.patientName}</span>
          <span className="block text-xs text-fg-muted" dir="ltr">{row.patientMobile}</span>
        </div>
      ),
    },
    { key: 'doctor', header: t('appointments.doctor'), render: (row) => <span className="whitespace-nowrap">{row.doctorName}</span> },
    {
      key: 'status',
      header: t('appointments.status'),
      render: (row) => (
        <Badge variant={STATUS_TONE[row.status] ?? 'neutral'} dot>
          {t(`appointments.statusLabels.${row.status}`)}
        </Badge>
      ),
    },
    { key: 'fee', header: t('appointments.fee'), align: 'end', render: (row) => <span className="whitespace-nowrap tabular-nums">{formatNumber(row.fee)}</span> },
    {
      key: 'actions',
      header: '',
      align: 'end',
      render: (row) =>
        canWrite && row.status !== 'cancelled' && row.status !== 'completed' ? (
          <div className="flex items-center justify-end gap-1">
            <Button variant="ghost" size="sm" onClick={() => setRescheduleFor(row)}>
              {t('appointments.reschedule')}
            </Button>
            <Button variant="danger-ghost" size="sm" onClick={() => setCancelId(row.id)}>
              {t('appointments.cancel')}
            </Button>
          </div>
        ) : null,
    },
  ];

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-5 p-4 md:p-6 lg:p-8">
      <PageHeader
        eyebrow={t('appointments.eyebrow')}
        title={t('appointments.title')}
        description={t('appointments.subtitle')}
        actions={
          <>
            <div className="inline-flex rounded-lg border border-border bg-surface p-0.5">
              {['today', 'week'].map((key) => (
                <button
                  key={key}
                  type="button"
                  onClick={() => setScope(key)}
                  className={`rounded-md px-3 py-1.5 text-xs font-bold transition-colors ${
                    scope === key ? 'bg-primary text-on-primary' : 'text-fg-muted hover:text-fg'
                  }`}
                >
                  {t(`appointments.range.${key}`)}
                </button>
              ))}
            </div>
            <Button variant="outline" size="sm" onClick={() => appointmentsQuery.refetch()} loading={appointmentsQuery.isFetching}>
              <span className="material-symbols-outlined text-[18px]">refresh</span>
              {t('appointments.refresh')}
            </Button>
          </>
        }
      />

      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <MetricCard
          icon="today"
          label={t('appointments.stats.today')}
          value={formatNumber(stats.today)}
          tone="primary"
          spark={trend.map((p) => p.total)}
          hint={updatedAt ? t('appointments.updatedAt', { time: updatedAt }) : undefined}
        />
        <MetricCard icon="hourglass_bottom" label={t('appointments.stats.pending')} value={formatNumber(stats.pending)} tone="warning" />
        <MetricCard icon="task_alt" label={t('appointments.stats.completed')} value={formatNumber(stats.completed)} tone="success" spark={trend.map((p) => p.completed)} />
        <MetricCard icon="cancel" label={t('appointments.stats.cancelled')} value={formatNumber(stats.cancelled)} tone="danger" spark={trend.map((p) => p.cancelled)} />
      </div>

      <div className="grid gap-5 lg:grid-cols-[minmax(340px,380px)_1fr] lg:items-start">
        {canWrite && <WalkInBookingForm doctors={doctors} services={services} />}

        <Card className="overflow-hidden">
          <CardHeader
            title={scope === 'today' ? t('appointments.range.today') : t('appointments.range.week')}
            description={t('appointments.showing', { total: rows.length })}
            action={<SearchInput value={query} onChange={setQuery} placeholder={t('common.search')} className="w-56" />}
          />
          <DataTable
            columns={columns}
            rows={rows}
            loading={appointmentsQuery.isLoading}
            empty={<p className="p-6 text-center text-sm text-fg-muted">{t('appointments.emptyDay')}</p>}
          />
        </Card>
      </div>

      <ConfirmDialog
        open={Boolean(cancelId)}
        title={t('appointments.cancelConfirmTitle')}
        description={t('appointments.cancelConfirmBody')}
        confirmLabel={t('appointments.cancel')}
        loading={cancelAppointment.isPending}
        onConfirm={confirmCancel}
        onClose={() => setCancelId(null)}
      />

      {rescheduleFor && (
        <RescheduleDialog appointment={rescheduleFor} onClose={() => setRescheduleFor(null)} />
      )}
    </div>
  );
}
