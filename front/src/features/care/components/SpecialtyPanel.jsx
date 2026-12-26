/* پنل ماژول‌های تخصصی بیمار: بارداری/مراقبت و سونوگرافی (در سطح بیمار).
   دندون‌نگاری داخل هر ویزیت (PatientClinicalPanel) مدیریت می‌شود. */
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { JalaliDateInput } from '@/shared/ui/JalaliDateInput';
import { jalaliToGregorian } from '@/core/utils/jalali';
import { formatJalali } from '@/core/utils/date';
import {
  useAddPrenatal,
  useAddUltrasound,
  useCreatePregnancy,
  useDoctors,
  usePregnancies,
  useRemoveUltrasound,
  useSetPregnancyStatus,
  useUltrasoundReports,
} from '../hooks/useCare';

const iso = (jalali) => { const g = jalaliToGregorian(jalali); return g ? g.toISOString() : undefined; };
const inputCls = 'rounded-lg border border-outline bg-surface-container-lowest px-2 py-1.5 text-sm';
const btnCls = 'rounded-lg bg-primary px-3 py-1.5 text-sm font-bold text-on-primary disabled:opacity-50';

export const SpecialtyPanel = ({ patientId, canWrite }) => {
  const { t } = useTranslation('care');
  return (
    <div className="mt-4 flex flex-col gap-4 border-t border-outline/30 pt-3">
      <h3 className="text-sm font-bold text-on-surface">{t('specialty.title')}</h3>
      {canWrite && <Pregnancies patientId={patientId} />}
      <Ultrasound patientId={patientId} canWrite={canWrite} />
    </div>
  );
};

const Pregnancies = ({ patientId }) => {
  const { t } = useTranslation('care');
  const query = usePregnancies(patientId);
  const doctorsQuery = useDoctors({ onlyActive: true });
  const create = useCreatePregnancy(patientId);
  const addVisit = useAddPrenatal(patientId);
  const setStatus = useSetPregnancyStatus(patientId);
  const [lmp, setLmp] = useState('');
  const [doctorId, setDoctorId] = useState('');
  const [visit, setVisit] = useState({ pregnancyId: '', date: '', week: '', heart: '' });

  const list = query.data ?? [];
  const doctors = doctorsQuery.data ?? [];

  const submitPregnancy = async (e) => {
    e.preventDefault();
    const lmpDate = iso(lmp);
    if (!lmpDate || !doctorId) return;
    await create.mutateAsync({ doctorId, lmpDate });
    setLmp('');
  };

  const submitVisit = async (e) => {
    e.preventDefault();
    const date = iso(visit.date);
    if (!visit.pregnancyId || !date || !visit.week) return;
    await addVisit.mutateAsync({
      pregnancyId: visit.pregnancyId, visitDate: date,
      gestationalWeek: Number(visit.week), fetalHeartBpm: visit.heart ? Number(visit.heart) : null,
    });
    setVisit({ pregnancyId: visit.pregnancyId, date: '', week: '', heart: '' });
  };

  return (
    <section className="flex flex-col gap-2">
      <h4 className="text-xs font-bold text-primary">{t('specialty.pregnancies')}</h4>

      <form onSubmit={submitPregnancy} className="flex flex-wrap items-end gap-2 rounded-lg bg-surface p-2">
        <select value={doctorId} onChange={(e) => setDoctorId(e.target.value)} className={inputCls}>
          <option value="">— {t('encounters.doctor')} —</option>
          {doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
        </select>
        <div className="flex flex-col">
          <span className="text-xs text-on-surface-variant">{t('specialty.lmp')}</span>
          <JalaliDateInput value={lmp} onChange={setLmp} className="min-w-36" />
        </div>
        <button type="submit" disabled={create.isPending} className={btnCls}>{t('specialty.addPregnancy')}</button>
      </form>

      {list.length === 0 && <p className="text-xs text-on-surface-variant">{t('specialty.noPregnancies')}</p>}

      {list.map((p) => (
        <div key={p.id} className="rounded-lg bg-surface p-2 text-sm">
          <div className="flex items-center justify-between">
            <span>
              <span className="font-bold">{t('specialty.edd')}: {formatJalali(p.edd)}</span>
              <span className="mr-2 text-xs text-on-surface-variant">({t(`specialty.status.${p.status}`)})</span>
            </span>
            <select value={p.status} onChange={(e) => setStatus.mutate({ pregnancyId: p.id, status: e.target.value })} className={inputCls}>
              {['active', 'delivered', 'closed'].map((s) => <option key={s} value={s}>{t(`specialty.status.${s}`)}</option>)}
            </select>
          </div>
          {p.visits?.length > 0 && (
            <ul className="mt-1 flex flex-col gap-0.5 text-xs text-on-surface-variant">
              {p.visits.map((v) => (
                <li key={v.id}>{formatJalali(v.visitDate)} · {v.gestationalWeek}w{v.fetalHeartBpm ? ` · ${v.fetalHeartBpm}bpm` : ''}</li>
              ))}
            </ul>
          )}
          <form onSubmit={submitVisit} className="mt-2 flex flex-wrap items-end gap-2">
            <div className="flex flex-col">
              <span className="text-xs text-on-surface-variant">{t('specialty.visitDate')}</span>
              <JalaliDateInput value={visit.date} onChange={(value) => setVisit((prev) => ({ ...prev, date: value }))} className="min-w-32" />
            </div>
            <input value={visit.week} onChange={(e) => setVisit((prev) => ({ ...prev, week: e.target.value }))} inputMode="numeric" placeholder={t('specialty.week')} className={`${inputCls} w-16`} />
            <input value={visit.heart} onChange={(e) => setVisit((prev) => ({ ...prev, heart: e.target.value }))} inputMode="numeric" placeholder="bpm" className={`${inputCls} w-16`} />
            <button type="button" onClick={() => setVisit({ pregnancyId: p.id, date: '', week: '', heart: '' })} className={`text-xs ${visit.pregnancyId === p.id ? 'font-bold text-primary' : 'text-on-surface-variant'}`}>{t('specialty.selectVisit')}</button>
            <button type="submit" disabled={addVisit.isPending || visit.pregnancyId !== p.id} className={btnCls}>{t('specialty.addVisit')}</button>
          </form>
        </div>
      ))}
    </section>
  );
};

const Ultrasound = ({ patientId, canWrite }) => {
  const { t } = useTranslation('care');
  const query = useUltrasoundReports(patientId);
  const add = useAddUltrasound(patientId);
  const remove = useRemoveUltrasound(patientId);
  const [form, setForm] = useState({ region: '', findings: '', impression: '' });

  const list = query.data ?? [];

  const submit = async (e) => {
    e.preventDefault();
    if (form.region.trim().length < 2 || form.findings.trim().length < 2) return;
    await add.mutateAsync({ region: form.region.trim(), findings: form.findings.trim(), impression: form.impression.trim() || null });
    setForm({ region: '', findings: '', impression: '' });
  };

  return (
    <section className="flex flex-col gap-2">
      <h4 className="text-xs font-bold text-primary">{t('specialty.ultrasound')}</h4>
      {list.length === 0 && <p className="text-xs text-on-surface-variant">{t('specialty.noUltrasound')}</p>}
      {list.map((r) => (
        <div key={r.id} className="rounded-lg bg-surface p-2 text-sm">
          <div className="flex items-center justify-between">
            <span className="font-bold">{r.region}</span>
            <span className="flex items-center gap-2">
              <span className="text-xs text-on-surface-variant">{formatJalali(r.examinedAt)}</span>
              {canWrite && <button type="button" onClick={() => remove.mutate(r.id)} className="text-xs text-danger">{t('common.delete')}</button>}
            </span>
          </div>
          <p className="text-xs text-on-surface">{r.findings}</p>
          {r.impression && <p className="text-xs text-on-surface-variant">{t('specialty.impression')}: {r.impression}</p>}
        </div>
      ))}
      {canWrite && (
        <form onSubmit={submit} className="flex flex-col gap-2 rounded-lg bg-surface p-2">
          <input value={form.region} onChange={(e) => setForm((p) => ({ ...p, region: e.target.value }))} placeholder={t('specialty.region')} className={inputCls} />
          <textarea value={form.findings} onChange={(e) => setForm((p) => ({ ...p, findings: e.target.value }))} placeholder={t('specialty.findings')} className={inputCls} rows={2} />
          <input value={form.impression} onChange={(e) => setForm((p) => ({ ...p, impression: e.target.value }))} placeholder={t('specialty.impression')} className={inputCls} />
          <button type="submit" disabled={add.isPending} className={btnCls}>{t('specialty.addUltrasound')}</button>
        </form>
      )}
    </section>
  );
};
