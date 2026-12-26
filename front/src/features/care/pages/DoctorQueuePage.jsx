/* صفحهٔ پنل پزشک — مسیر: /doctor.
   پزشک صفِ خودش را می‌بیند: بیمار فعلی با تایمر زندهٔ ویزیت،
   تخمین در برابر مدت واقعی، و اکشن‌های صدا/شروع/پایان/غیبت.
   دسترسی: نقش doctor (care.read / care.write). لینک حساب↔پزشک خودکار با موبایل. */
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useLogout } from '@/core/auth/useLogout';
import { formatNumber } from '@/core/utils/persianNumber';
import { formatJalali } from '@/core/utils/date';
import { BrandLogo } from '@/shared/ui/BrandLogo';
import { Card, CardHeader, CardBody } from '@/shared/ui/Card';
import { Badge } from '@/shared/ui/Badge';
import { Button } from '@/shared/ui/Button';
import { useMyDoctor, useLinkMyDoctor, useQueueActions, useQueueState } from '../hooks/useCare';
import { useQueueLive } from '../hooks/useQueueLive';

const pad = (n) => String(n).padStart(2, '0');
const formatClock = (ms) => {
  const total = Math.max(0, Math.floor(ms / 1000));
  return `${pad(Math.floor(total / 60))}:${pad(total % 60)}`;
};

const toneFor = (status) => {
  if (status === 'inConsult') return 'primary';
  if (status === 'called') return 'warning';
  if (status === 'done') return 'success';
  return 'neutral';
};

export const DoctorQueuePage = () => {
  const { t } = useTranslation(['care', 'shell']);
  const { logout } = useLogout();

  const doctorQuery = useMyDoctor();
  const linkDoctor = useLinkMyDoctor();
  const doctor = doctorQuery.data ?? null;
  const doctorId = doctor?.id ?? '';

  const stateQuery = useQueueState(doctorId);
  useQueueLive(doctorId);
  const actions = useQueueActions(doctorId);
  const state = stateQuery.data;
  const current = state?.current ?? null;
  const waiting = Array.isArray(state?.waiting) ? state.waiting : [];

  // تایمر زنده فقط وقتی ویزیت در جریان است.
  const [tick, setTick] = useState(Date.now());
  const started = current?.status === 'inConsult' && current?.startedAtUtc
    ? new Date(current.startedAtUtc).getTime()
    : null;
  useEffect(() => {
    if (!started) return undefined;
    setTick(Date.now());
    const id = setInterval(() => setTick(Date.now()), 1000);
    return () => clearInterval(id);
  }, [started]);
  const elapsedMs = started ? tick - started : 0;

  if (doctorQuery.isLoading)
    return (
      <div className="grid min-h-screen place-items-center bg-canvas">
        <span className="material-symbols-outlined animate-spin text-4xl text-primary">progress_activity</span>
      </div>
    );

  return (
    <div className="min-h-screen bg-canvas text-fg">
      <header className="sticky top-0 z-10 border-b border-outline-variant bg-surface/90 backdrop-blur">
        <div className="mx-auto flex max-w-[1200px] items-center justify-between gap-3 px-4 py-3 md:px-6">
          <BrandLogo size={40} />
          <div className="flex items-center gap-2">
            <Link to="/board" className="hidden sm:inline-flex">
              <Button variant="ghost" size="sm">
                <span className="material-symbols-outlined text-[18px]">tv</span>
                {t('doctor.board', { ns: 'shell' })}
              </Button>
            </Link>
            <Button variant="outline" size="sm" onClick={() => logout()}>
              {t('logout', { ns: 'shell' })}
            </Button>
          </div>
        </div>
      </header>

      <main className="mx-auto max-w-[1200px] px-4 py-5 md:px-6 md:py-8">
        {!doctor ? (
          <Card>
            <CardHeader title={t('doctor.notLinkedTitle')} />
            <CardBody className="space-y-4">
              <p className="text-sm text-fg-muted">{t('doctor.notLinkedBody')}</p>
              <Button
                onClick={() => linkDoctor.mutateAsync()}
                loading={linkDoctor.isPending}
              >
                {t('doctor.linkButton')}
              </Button>
            </CardBody>
          </Card>
        ) : (
          <>
            <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
              <div>
                <h1 className="text-xl font-black text-fg">{doctor.fullName}</h1>
                <p className="text-sm text-fg-muted">
                  {t('doctor.today')} · {formatJalali(new Date())}
                </p>
              </div>
              <Badge variant="primary" dot>
                {t('doctor.waitingCount', { total: formatNumber(waiting.length) })}
              </Badge>
            </div>

            <div className="grid gap-4 lg:grid-cols-[minmax(0,1fr)_360px]">
              {/* الان */}
              <Card>
                <CardHeader
                  title={t('queue.now')}
                  action={
                    <Badge variant={toneFor(current?.status)}>
                      {current ? t(`queue.status.${current.status}`) : t('queue.idle')}
                    </Badge>
                  }
                />
                <CardBody>
                  {current ? (
                    <div className="space-y-5">
                      <div className="flex items-end justify-between gap-4">
                        <div>
                          <p className="text-6xl font-black tabular-nums text-primary">
                            #{formatNumber(current.queueNumber)}
                          </p>
                          <p className="mt-1 text-base font-bold text-fg">{current.patientName}</p>
                        </div>
                        {current.status === 'inConsult' && (
                          <div className="text-left">
                            <p className="text-4xl font-black tabular-nums text-fg">
                              {formatClock(elapsedMs)}
                            </p>
                            <p className="text-xs text-fg-muted">{t('doctor.elapsed')}</p>
                          </div>
                        )}
                      </div>

                      <div className="flex flex-wrap gap-2 text-xs text-fg-muted">
                        {current.predictedMinutes != null && (
                          <span className="rounded-full bg-surface-container px-3 py-1">
                            {t('doctor.predicted')}: {formatNumber(current.predictedMinutes)} {t('queue.minutes')}
                          </span>
                        )}
                        {current.actualMinutes != null && (
                          <span className="rounded-full bg-surface-container px-3 py-1">
                            {t('doctor.actual')}: {formatNumber(current.actualMinutes)} {t('queue.minutes')}
                          </span>
                        )}
                      </div>

                      <div className="flex flex-wrap gap-2">
                        {current.status === 'called' && (
                          <Button
                            onClick={() => actions.start.mutateAsync(current.id)}
                            loading={actions.start.isPending}
                          >
                            {t('queue.start')}
                          </Button>
                        )}
                        {(current.status === 'called' || current.status === 'inConsult') && (
                          <Button
                            variant="primary"
                            onClick={() => actions.finish.mutateAsync({ id: current.id, minutes: null })}
                            loading={actions.finish.isPending}
                          >
                            {t('queue.finish')}
                          </Button>
                        )}
                        {current.status === 'called' && (
                          <Button
                            variant="danger"
                            onClick={() => actions.absent.mutateAsync(current.id)}
                            loading={actions.absent.isPending}
                          >
                            {t('queue.absent')}
                          </Button>
                        )}
                      </div>
                    </div>
                  ) : (
                    <div className="space-y-4 py-4">
                      <p className="text-sm text-fg-muted">{t('doctor.noCurrent')}</p>
                      <Button
                        onClick={() => actions.callNext.mutateAsync()}
                        loading={actions.callNext.isPending}
                        disabled={waiting.length === 0}
                      >
                        {t('queue.callNext')}
                      </Button>
                    </div>
                  )}
                </CardBody>
              </Card>

              {/* در انتظار */}
              <Card>
                <CardHeader title={t('queue.waiting')} />
                <CardBody className="space-y-2">
                  {waiting.length === 0 ? (
                    <p className="py-2 text-sm text-fg-muted">{t('doctor.emptyQueue')}</p>
                  ) : (
                    <>
                      {!current && (
                        <Button
                          className="mb-1 w-full"
                          onClick={() => actions.callNext.mutateAsync()}
                          loading={actions.callNext.isPending}
                        >
                          {t('queue.callNext')}
                        </Button>
                      )}
                      <ul className="space-y-2">
                        {waiting.map((ticket) => (
                          <li
                            key={ticket.id}
                            className="card flex items-center justify-between gap-3 px-3 py-2"
                          >
                            <div className="flex items-center gap-3">
                              <span className="grid h-9 w-9 place-items-center rounded-full bg-primary-soft text-sm font-black text-primary tabular-nums">
                                {formatNumber(ticket.queueNumber)}
                              </span>
                              <div>
                                <p className="text-sm font-bold text-fg">{ticket.patientName}</p>
                                {ticket.estimatedWaitMinutes != null && (
                                  <p className="text-xs text-fg-muted">
                                    ≈ {formatNumber(ticket.estimatedWaitMinutes)} {t('queue.minutes')}
                                  </p>
                                )}
                              </div>
                            </div>
                            <Button
                              size="sm"
                              variant="ghost"
                              onClick={() => actions.checkIn.mutateAsync(ticket.id)}
                              loading={actions.checkIn.isPending}
                              disabled={ticket.isArrived}
                            >
                              {ticket.isArrived ? t('queue.arrived') : t('queue.checkIn')}
                            </Button>
                          </li>
                        ))}
                      </ul>
                    </>
                  )}
                </CardBody>
              </Card>
            </div>
          </>
        )}
      </main>
    </div>
  );
};

export default DoctorQueuePage;
