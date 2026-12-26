/* صفحهٔ صف پذیرش — مسیر: /clinic/queue.
   انتخاب پزشک؛ صف امروز با polling زنده: افزودن، رسیدن، صدا زدن، شروع/پایان/غیبت.
   مجوز: care.read / care.write. */
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/core/auth/useAuth';
import { PERMISSIONS } from '@/core/access/permissions';
import { formatNumber } from '@/core/utils/persianNumber';
import { PageHeader } from '@/shared/ui/PageHeader';
import { Card, CardHeader, CardBody } from '@/shared/ui/Card';
import { Badge } from '@/shared/ui/Badge';
import { Button } from '@/shared/ui/Button';
import { Field } from '@/shared/ui/Field';
import { Input, Select } from '@/shared/ui/Input';
import { EmptyState } from '@/shared/ui/States';
import { useDoctors, useQueueActions, useQueueState } from '../hooks/useCare';
import { useQueueLive } from '../hooks/useQueueLive';

const blankEnqueue = () => ({ fullName: '', mobile: '', source: 'walkIn' });

export default function CareQueuePage() {
  const { t } = useTranslation('care');
  const { hasPermission } = useAuth();
  const canWrite = hasPermission(PERMISSIONS.CARE_WRITE);

  const doctorsQuery = useDoctors({ onlyActive: true });
  const doctors = doctorsQuery.data ?? [];
  const [doctorId, setDoctorId] = useState('');
  const [form, setForm] = useState(blankEnqueue);

  useEffect(() => {
    if (!doctorId && doctors.length > 0) setDoctorId(doctors[0].id);
  }, [doctors, doctorId]);

  const stateQuery = useQueueState(doctorId);
  useQueueLive(doctorId);
  const actions = useQueueActions(doctorId);
  const state = stateQuery.data;
  const current = state?.current ?? null;
  const waiting = Array.isArray(state?.waiting) ? state.waiting : [];

  const submitEnqueue = async (event) => {
    event.preventDefault();
    if (form.mobile.trim().length !== 11 || form.fullName.trim().length < 3) return;
    await actions.enqueue.mutateAsync({
      patientFullName: form.fullName.trim(),
      patientMobile: form.mobile.trim(),
      source: form.source,
    });
    setForm(blankEnqueue());
  };

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-5 p-4 md:p-6 lg:p-8">
      <PageHeader
        eyebrow={t('queue.eyebrow')}
        title={t('queue.title')}
        description={t('queue.subtitle')}
        actions={
          <>
            <Select value={doctorId} onChange={(e) => setDoctorId(e.target.value)} className="w-48">
              {doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
            </Select>
            <Link to="/board">
              <Button variant="outline" size="md">
                <span className="material-symbols-outlined text-[18px]">display_settings</span>
                {t('queue.openBoard')}
              </Button>
            </Link>
          </>
        }
      />

      <div className="grid gap-5 lg:grid-cols-[minmax(320px,360px)_1fr] lg:items-start">
        {canWrite && (
          <Card>
            <CardHeader title={t('queue.enqueueTitle')} description={t('queue.enqueueHint')} />
            <CardBody>
              <form onSubmit={submitEnqueue} className="flex flex-col gap-3.5">
                <Field label={t('queue.name')} htmlFor="q-name" required>
                  <Input id="q-name" value={form.fullName} onChange={(e) => setForm((p) => ({ ...p, fullName: e.target.value }))} />
                </Field>
                <Field label={t('queue.mobile')} htmlFor="q-mobile" required>
                  <Input id="q-mobile" inputMode="numeric" maxLength={11} value={form.mobile} onChange={(e) => setForm((p) => ({ ...p, mobile: e.target.value }))} dir="ltr" />
                </Field>
                <Field label={t('queue.source')} htmlFor="q-source">
                  <Select id="q-source" value={form.source} onChange={(e) => setForm((p) => ({ ...p, source: e.target.value }))}>
                    <option value="walkIn">{t('queue.walkIn')}</option>
                    <option value="online">{t('queue.online')}</option>
                  </Select>
                </Field>
                <Button type="submit" loading={actions.enqueue.isPending} className="w-full">
                  {t('queue.enqueue')}
                </Button>
              </form>
            </CardBody>
          </Card>
        )}

        <div className="grid gap-5 md:grid-cols-2">
          <Card className="overflow-hidden">
            <CardHeader title={t('queue.now')} action={<Badge variant="primary" dot>{current ? t(`queue.status.${current.status}`) : t('queue.idle')}</Badge>} />
            <CardBody>
              {current ? (
                <div className="flex flex-col items-center gap-2 py-2 text-center">
                  <p className="text-6xl font-black tabular-nums text-primary">#{formatNumber(current.queueNumber)}</p>
                  <p className="text-base font-bold text-fg">{current.patientName}</p>
                  {canWrite && (
                    <div className="mt-2 flex flex-wrap justify-center gap-2">
                      {current.status === 'called' && (
                        <Button size="sm" onClick={() => actions.start.mutateAsync(current.id)} loading={actions.start.isPending}>
                          {t('queue.start')}
                        </Button>
                      )}
                      <Button size="sm" variant="secondary" onClick={() => actions.finish.mutateAsync({ id: current.id, minutes: null })} loading={actions.finish.isPending}>
                        {t('queue.finish')}
                      </Button>
                      <Button size="sm" variant="danger-ghost" onClick={() => actions.absent.mutateAsync(current.id)}>
                        {t('queue.absent')}
                      </Button>
                    </div>
                  )}
                </div>
              ) : (
                <EmptyState icon={<span className="material-symbols-outlined text-[28px]">hourglass_empty</span>} title={t('queue.noCurrent')} />
              )}
            </CardBody>
          </Card>

          <Card className="overflow-hidden">
            <CardHeader
              title={t('queue.waiting')}
              description={t('queue.waitingCount', { total: waiting.length })}
              action={
                canWrite ? (
                  <Button size="sm" onClick={() => actions.callNext.mutateAsync()} loading={actions.callNext.isPending} disabled={waiting.length === 0}>
                    <span className="material-symbols-outlined text-[18px]">ring_volume</span>
                    {t('queue.callNext')}
                  </Button>
                ) : null
              }
            />
            <CardBody className="p-2">
              {waiting.length === 0 ? (
                <EmptyState icon={<span className="material-symbols-outlined text-[28px]">groups</span>} title={t('queue.empty')} className="py-8" />
              ) : (
                <ul className="flex flex-col gap-1.5">
                  {waiting.map((ticket) => (
                    <li key={ticket.id} className="flex items-center justify-between rounded-xl border border-border bg-surface px-3 py-2.5">
                      <div className="flex items-center gap-3">
                        <span className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary-soft text-sm font-extrabold text-primary tabular-nums">
                          {formatNumber(ticket.queueNumber)}
                        </span>
                        <div>
                          <p className="text-sm font-semibold text-fg">{ticket.patientName}</p>
                          {ticket.estimatedWaitMinutes != null && (
                            <p className="text-xs text-fg-muted">≈ {formatNumber(ticket.estimatedWaitMinutes)} {t('queue.minutes')}</p>
                          )}
                          {!ticket.isArrived && <p className="text-xs text-fg-muted">{t('queue.notArrived')}</p>}
                        </div>
                      </div>
                      {canWrite && !ticket.isArrived && (
                        <Button size="sm" variant="outline" onClick={() => actions.checkIn.mutateAsync(ticket.id)}>
                          {t('queue.arrived')}
                        </Button>
                      )}
                    </li>
                  ))}
                </ul>
              )}
            </CardBody>
          </Card>
        </div>
      </div>
    </div>
  );
}
