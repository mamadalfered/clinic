/* پنل بالینی بیمار: ثبت ویزیت، فهرست ویزیت‌ها، و صدور نسخه برای هر ویزیت.
   فقط در پنل پذیرش (care.read/care.write) استفاده می‌شود. */
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { formatJalaliDateTime } from '@/core/utils/date';
import {
  useAddDental,
  useCreateEncounter,
  useCreatePrescription,
  useDentalEntries,
  useDoctors,
  useEncounterPrescriptions,
  useIssueRefill,
  usePatientEncounters,
  useRemoveDental,
} from '../hooks/useCare';

const blankEncounter = () => ({ doctorId: '', chiefComplaint: '', diagnosis: '', temperature: '', pulse: '' });

export const PatientClinicalPanel = ({ patientId, canWrite }) => {
  const { t } = useTranslation('care');
  const [form, setForm] = useState(blankEncounter);
  const [rxFor, setRxFor] = useState(null);
  const [rx, setRx] = useState({ drugName: '', dose: '', frequency: '', durationDays: '', refillsAllowed: '0' });
  const [interactions, setInteractions] = useState([]);

  const encountersQuery = usePatientEncounters(patientId);
  const doctorsQuery = useDoctors({ onlyActive: true });
  const createEncounter = useCreateEncounter();
  const createPrescription = useCreatePrescription();

  const encounters = encountersQuery.data ?? [];
  const doctors = doctorsQuery.data ?? [];
  const set = (key) => (event) => setForm((prev) => ({ ...prev, [key]: event.target.value }));

  const submitEncounter = async (event) => {
    event.preventDefault();
    if (!form.doctorId || form.chiefComplaint.trim().length < 2) return;
    await createEncounter.mutateAsync({
      patientId,
      payload: {
        doctorId: form.doctorId,
        chiefComplaint: form.chiefComplaint.trim(),
        diagnosis: form.diagnosis.trim() || null,
        temperatureC: form.temperature ? Number(form.temperature) : null,
        pulse: form.pulse ? Number(form.pulse) : null,
      },
    });
    setForm(blankEncounter());
  };

  const submitPrescription = async (encounterId) => {
    if (rx.drugName.trim().length < 1) return;
    const result = await createPrescription.mutateAsync({
      encounterId,
      payload: {
        notes: null,
        items: [{
          drugName: rx.drugName.trim(),
          dose: rx.dose.trim() || null,
          frequency: rx.frequency.trim() || null,
          durationDays: rx.durationDays ? Number(rx.durationDays) : null,
          refillsAllowed: rx.refillsAllowed ? Number(rx.refillsAllowed) : 0,
        }],
      },
    });
    setInteractions(result?.interactions ?? []);
    setRx({ drugName: '', dose: '', frequency: '', durationDays: '', refillsAllowed: '0' });
    setRxFor(null);
  };

  return (
    <div className="mt-4 flex flex-col gap-3 border-t border-outline/30 pt-3">
      <h3 className="text-sm font-bold text-on-surface">{t('encounters.title')}</h3>

      {interactions.length > 0 && (
        <div className="flex flex-col gap-1 rounded-lg border border-danger/40 bg-danger-soft p-2">
          <p className="flex items-center gap-1 text-xs font-bold text-danger">
            <span className="material-symbols-outlined text-[16px]">warning</span>
            {t('prescriptions.interactions')}
          </p>
          {interactions.map((it, i) => (
            <p key={i} className="text-xs text-on-surface">
              <span className="font-bold">{it.drugA}</span> × <span className="font-bold">{it.drugB}</span>
              {it.description ? ` — ${it.description}` : ''}
              <span className="mr-1 rounded bg-danger/15 px-1 text-[10px] text-danger">{t(`prescriptions.severity.${it.severity}`)}</span>
            </p>
          ))}
        </div>
      )}

      {canWrite && (
        <form onSubmit={submitEncounter} className="grid gap-2 rounded-xl bg-surface p-3 sm:grid-cols-2">
          <select required value={form.doctorId} onChange={set('doctorId')} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1.5 text-sm">
            <option value="">— {t('encounters.doctor')} —</option>
            {doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
          </select>
          <input required value={form.chiefComplaint} onChange={set('chiefComplaint')} placeholder={t('encounters.complaint')} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1.5 text-sm" />
          <input value={form.diagnosis} onChange={set('diagnosis')} placeholder={t('encounters.diagnosis')} className="rounded-lg border border-outline bg-surface-container-lowest px-2 py-1.5 text-sm" />
          <div className="flex gap-2">
            <input value={form.temperature} onChange={set('temperature')} inputMode="decimal" placeholder={t('encounters.temperature')} className="w-1/2 rounded-lg border border-outline bg-surface-container-lowest px-2 py-1.5 text-sm" />
            <input value={form.pulse} onChange={set('pulse')} inputMode="numeric" placeholder={t('encounters.pulse')} className="w-1/2 rounded-lg border border-outline bg-surface-container-lowest px-2 py-1.5 text-sm" />
          </div>
          <button type="submit" disabled={createEncounter.isPending} className="rounded-lg bg-primary px-3 py-1.5 text-sm font-bold text-on-primary sm:col-span-2 disabled:opacity-50">
            {t('encounters.add')}
          </button>
        </form>
      )}

      {encounters.length === 0 && <p className="text-sm text-on-surface-variant">{t('encounters.empty')}</p>}

      {encounters.map((enc) => (
        <div key={enc.id} className="rounded-xl bg-surface p-3 text-sm">
          <div className="flex items-center justify-between">
            <p className="font-bold">{enc.chiefComplaint}</p>
            <span className="text-xs text-on-surface-variant">{formatJalaliDateTime(enc.createdAt)}</span>
          </div>
          <p className="text-on-surface-variant">{enc.doctorName}{enc.diagnosis ? ` · ${enc.diagnosis}` : ''}</p>

          <PrescriptionList encounterId={enc.id} />

          {canWrite && <DentalSection encounterId={enc.id} />}

          {canWrite && (
            rxFor === enc.id ? (
              <div className="mt-2 grid gap-2 rounded-lg bg-surface-container-lowest p-2">
                <input value={rx.drugName} onChange={(e) => setRx((p) => ({ ...p, drugName: e.target.value }))} placeholder={t('prescriptions.drug')} className="rounded-lg border border-outline bg-surface px-2 py-1.5 text-sm" />
                <div className="flex gap-2">
                  <input value={rx.dose} onChange={(e) => setRx((p) => ({ ...p, dose: e.target.value }))} placeholder={t('prescriptions.dose')} className="flex-1 rounded-lg border border-outline bg-surface px-2 py-1.5 text-sm" />
                  <input value={rx.frequency} onChange={(e) => setRx((p) => ({ ...p, frequency: e.target.value }))} placeholder={t('prescriptions.frequency')} className="flex-1 rounded-lg border border-outline bg-surface px-2 py-1.5 text-sm" />
                  <input value={rx.durationDays} onChange={(e) => setRx((p) => ({ ...p, durationDays: e.target.value }))} inputMode="numeric" placeholder={t('prescriptions.days')} className="w-16 rounded-lg border border-outline bg-surface px-2 py-1.5 text-sm" />
                  <input value={rx.refillsAllowed} onChange={(e) => setRx((p) => ({ ...p, refillsAllowed: e.target.value }))} inputMode="numeric" placeholder={t('prescriptions.refills')} className="w-16 rounded-lg border border-outline bg-surface px-2 py-1.5 text-sm" />
                </div>
                <div className="flex gap-2">
                  <button type="button" onClick={() => submitPrescription(enc.id)} disabled={createPrescription.isPending} className="rounded-lg bg-primary px-3 py-1.5 text-xs font-bold text-on-primary disabled:opacity-50">
                    {t('prescriptions.add')}
                  </button>
                  <button type="button" onClick={() => setRxFor(null)} className="rounded-lg px-3 py-1.5 text-xs">{t('common.cancel')}</button>
                </div>
              </div>
            ) : (
              <button type="button" onClick={() => { setRxFor(enc.id); setRx({ drugName: '', dose: '', frequency: '', durationDays: '' }); }} className="mt-2 rounded-lg border border-primary/40 px-3 py-1 text-xs font-bold text-primary">
                {t('prescriptions.add')}
              </button>
            )
          )}
        </div>
      ))}
    </div>
  );
};

const PrescriptionList = ({ encounterId }) => {
  const { t } = useTranslation('care');
  const query = useEncounterPrescriptions(encounterId);
  const refill = useIssueRefill();
  const list = query.data ?? [];
  if (list.length === 0) return null;
  return (
    <div className="mt-2 flex flex-col gap-2">
      {list.map((rx) => (
        <div key={rx.id} className="rounded-lg bg-surface-container-lowest p-2">
          <p className="text-xs font-bold text-primary">{t('prescriptions.title')}</p>
          <ul className="mt-1 flex flex-col gap-1">
            {rx.items.map((item) => (
              <li key={item.id} className="flex items-center justify-between gap-2 text-xs text-on-surface">
                <span>
                  <span className="font-bold">{item.drugName}</span>
                  {item.dose ? ` · ${item.dose}` : ''}
                  {item.frequency ? ` · ${item.frequency}` : ''}
                  {item.durationDays ? ` · ${item.durationDays} ${t('prescriptions.daysUnit')}` : ''}
                  {item.refillsAllowed > 0 ? ` · ${t('prescriptions.refillCount', { used: item.refillsUsed, allowed: item.refillsAllowed })}` : ''}
                </span>
                {item.canRefill && (
                  <button
                    type="button"
                    onClick={() => refill.mutate({ prescriptionId: rx.id, itemId: item.id })}
                    disabled={refill.isPending}
                    className="shrink-0 rounded border border-primary/40 px-2 py-0.5 text-[11px] font-bold text-primary disabled:opacity-50"
                  >
                    {t('prescriptions.refill')}
                  </button>
                )}
              </li>
            ))}
          </ul>
        </div>
      ))}
    </div>
  );
};

const DENTAL_FINDINGS = ['healthy', 'caries', 'filling', 'crown', 'rootCanal', 'missing', 'extraction'];

const DentalSection = ({ encounterId }) => {
  const { t } = useTranslation('care');
  const query = useDentalEntries(encounterId);
  const add = useAddDental(encounterId);
  const remove = useRemoveDental(encounterId);
  const [form, setForm] = useState({ toothNumber: '', finding: 'caries', surface: '' });

  const list = query.data ?? [];

  const submit = async (event) => {
    event.preventDefault();
    if (!form.toothNumber) return;
    await add.mutateAsync({
      toothNumber: Number(form.toothNumber),
      finding: form.finding,
      surface: form.surface.trim() || null,
    });
    setForm({ toothNumber: '', finding: 'caries', surface: '' });
  };

  return (
    <div className="mt-2 flex flex-col gap-2 rounded-lg bg-surface-container-lowest p-2">
      <p className="text-xs font-bold text-primary">{t('specialty.dental')}</p>
      {list.length > 0 && (
        <ul className="flex flex-wrap gap-1">
          {list.map((entry) => (
            <li key={entry.id} className="flex items-center gap-1 rounded bg-surface px-1.5 py-0.5 text-xs">
              <span className="font-bold">{entry.toothNumber}</span>
              {entry.surface ? `/${entry.surface}` : ''}
              <span className="text-on-surface-variant">{t(`specialty.finding.${entry.finding}`)}</span>
              <button type="button" onClick={() => remove.mutate(entry.id)} className="text-danger">×</button>
            </li>
          ))}
        </ul>
      )}
      <form onSubmit={submit} className="flex flex-wrap gap-2">
        <input value={form.toothNumber} onChange={(e) => setForm((p) => ({ ...p, toothNumber: e.target.value }))} inputMode="numeric" placeholder={t('specialty.tooth')} className="w-16 rounded-lg border border-outline bg-surface px-2 py-1 text-xs" />
        <select value={form.finding} onChange={(e) => setForm((p) => ({ ...p, finding: e.target.value }))} className="rounded-lg border border-outline bg-surface px-2 py-1 text-xs">
          {DENTAL_FINDINGS.map((f) => <option key={f} value={f}>{t(`specialty.finding.${f}`)}</option>)}
        </select>
        <input value={form.surface} onChange={(e) => setForm((p) => ({ ...p, surface: e.target.value }))} placeholder={t('specialty.surface')} className="w-16 rounded-lg border border-outline bg-surface px-2 py-1 text-xs" />
        <button type="submit" disabled={add.isPending} className="rounded-lg bg-primary px-2 py-1 text-xs font-bold text-on-primary disabled:opacity-50">{t('specialty.addTooth')}</button>
      </form>
    </div>
  );
};
