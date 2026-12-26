/* لیست انتظار — مسیر: /clinic/waitlist.
   ⚠️ باید export default داشته باشد چون در AppRouter با lazy() بارگذاری می‌شود. */
import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { PageHeader } from '@/shared/ui/PageHeader';
import { Card, CardHeader, CardBody } from '@/shared/ui/Card';
import { DataTable } from '@/shared/ui/DataTable';
import { Badge } from '@/shared/ui/Badge';
import { Button } from '@/shared/ui/Button';
import { Field } from '@/shared/ui/Field';
import { Input, Select } from '@/shared/ui/Input';
import { JalaliDateInput } from '@/shared/ui/JalaliDateInput';
import { EmptyState } from '@/shared/ui/States';
import { jalaliToGregorian } from '@/core/utils/jalali';
import { formatJalali } from '@/core/utils/date';
import { formatNumber } from '@/core/utils/persianNumber';
import {
  usePatients,
  useDoctors,
  useWaitlist,
  useAddWaitlist,
  useSetWaitlistStatus,
  useRemoveWaitlist,
} from '../hooks/useCare';

const STATUS_TONE = {
  waiting: 'warning',
  notified: 'info',
  scheduled: 'success',
  cancelled: 'neutral',
};

export default function WaitlistPage() {
  const { t } = useTranslation('care');
  const [form, setForm] = useState({ patientId: '', doctorId: '', date: '', note: '' });

  const patientsQuery = usePatients({});
  const doctorsQuery = useDoctors({ onlyActive: true });
  const waitlistQuery = useWaitlist({});
  const addWaitlist = useAddWaitlist();
  const setStatus = useSetWaitlistStatus();
  const removeWaitlist = useRemoveWaitlist();

  const patients = patientsQuery.data?.items ?? [];
  const doctors = doctorsQuery.data ?? [];
  const rows = waitlistQuery.data ?? [];

  const canSubmit = form.patientId && form.doctorId && form.date;

  const submit = () => {
    if (!canSubmit) return;
    const g = jalaliToGregorian(form.date);
    if (!g) return;
    addWaitlist.mutate({
      patientId: form.patientId,
      doctorId: form.doctorId,
      preferredDateUtc: g.toISOString(),
      note: form.note || null,
    });
    setForm({ patientId: '', doctorId: '', date: '', note: '' });
  };

  const columns = useMemo(
    () => [
      { key: 'patientName', header: t('waitlist.patient'), render: (r) => <span className="font-semibold text-fg">{r.patientName}</span> },
      { key: 'doctorName', header: t('waitlist.doctor'), render: (r) => r.doctorName || '—' },
      { key: 'preferredDateUtc', header: t('waitlist.date'), render: (r) => <span className="tabular-nums">{formatJalali(r.preferredDateUtc)}</span> },
      {
        key: 'status',
        header: t('waitlist.status'),
        render: (r) => <Badge variant={STATUS_TONE[r.status] ?? 'neutral'} dot>{t(`waitlist.statuses.${r.status}`)}</Badge>,
      },
      {
        key: 'actions',
        header: '',
        align: 'end',
        render: (r) => (
          <div className="flex items-center justify-end gap-1">
            {r.status === 'waiting' && (
              <Button size="sm" variant="ghost" onClick={() => setStatus.mutate({ id: r.id, status: 'notified' })}>
                {t('waitlist.notify')}
              </Button>
            )}
            {r.status !== 'scheduled' && r.status !== 'cancelled' && (
              <Button size="sm" variant="ghost" onClick={() => setStatus.mutate({ id: r.id, status: 'scheduled' })}>
                {t('waitlist.schedule')}
              </Button>
            )}
            <Button size="sm" variant="ghost" onClick={() => removeWaitlist.mutate(r.id)}>
              {t('common.delete')}
            </Button>
          </div>
        ),
      },
    ],
    [t, setStatus, removeWaitlist],
  );

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-5 p-4 md:p-6 lg:p-8">
      <PageHeader eyebrow={t('waitlist.eyebrow')} title={t('waitlist.title')} description={t('waitlist.subtitle')} />

      <Card>
        <CardHeader title={t('waitlist.addTitle')} />
        <CardBody>
          <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4 lg:items-end">
            <Field label={t('waitlist.patient')}>
              <Select value={form.patientId} onChange={(e) => setForm((p) => ({ ...p, patientId: e.target.value }))}>
                <option value="">{t('waitlist.selectPatient')}</option>
                {patients.map((p) => (
                  <option key={p.id} value={p.id}>{p.fullName}</option>
                ))}
              </Select>
            </Field>
            <Field label={t('waitlist.doctor')}>
              <Select value={form.doctorId} onChange={(e) => setForm((p) => ({ ...p, doctorId: e.target.value }))}>
                <option value="">{t('waitlist.selectDoctor')}</option>
                {doctors.map((d) => (
                  <option key={d.id} value={d.id}>{d.fullName}</option>
                ))}
              </Select>
            </Field>
            <Field label={t('waitlist.date')}>
              <JalaliDateInput value={form.date} onChange={(value) => setForm((p) => ({ ...p, date: value }))} />
            </Field>
            <Field label={t('waitlist.note')}>
              <Input value={form.note} onChange={(e) => setForm((p) => ({ ...p, note: e.target.value }))} placeholder={t('waitlist.noteHint')} />
            </Field>
          </div>
          <div className="mt-4">
            <Button onClick={submit} disabled={!canSubmit || addWaitlist.isPending}>{t('waitlist.add')}</Button>
          </div>
        </CardBody>
      </Card>

      <Card className="overflow-hidden">
        <CardHeader title={t('waitlist.listTitle')} action={<span className="text-xs text-fg-muted">{formatNumber(rows.length)}</span>} />
        <CardBody className="p-0">
          <DataTable
            columns={columns}
            rows={rows}
            loading={waitlistQuery.isLoading}
            striped
            empty={<EmptyState icon="hourglass_top" title={t('waitlist.empty')} />}
          />
        </CardBody>
      </Card>
    </div>
  );
}
