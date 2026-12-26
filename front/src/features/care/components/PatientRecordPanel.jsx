/* پنل پروندهٔ ساخت‌یافتهٔ بیمار: گروه خونی، آلرژی، بیماری مزمن، سابقهٔ خانوادگی
   و پیوست‌ها (آزمایش/تصویر). فقط در پنل پذیرش استفاده می‌شود. */
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { fileUrl, filesApi } from '@/core/api/filesApi';
import { formatJalali } from '@/core/utils/date';
import {
  useAddAllergy,
  useAddAttachment,
  useAddCondition,
  useAddFamilyHistory,
  usePatientMedications,
  usePatientSummary,
  useRemoveAllergy,
  useRemoveAttachment,
  useRemoveCondition,
  useRemoveFamilyHistory,
  useSetBloodType,
  useSetEmergencyContact,
} from '../hooks/useCare';

const BLOOD_TYPES = ['A+', 'A-', 'B+', 'B-', 'AB+', 'AB-', 'O+', 'O-'];
const inputCls = 'rounded-lg border border-outline bg-surface-container-lowest px-2 py-1.5 text-sm';
const btnCls = 'rounded-lg bg-primary px-3 py-1.5 text-sm font-bold text-on-primary disabled:opacity-50';
const delCls = 'text-xs text-danger px-1';

export const PatientRecordPanel = ({ patientId, canWrite }) => {
  const { t } = useTranslation('care');
  const summaryQuery = usePatientSummary(patientId);
  const setBloodType = useSetBloodType(patientId);
  const setEmergency = useSetEmergencyContact();
  const data = summaryQuery.data;
  const [emergency, setEmergencyValue] = useState(data?.patient?.emergencyContact ?? '');

  return (
    <div className="mt-4 flex flex-col gap-4 border-t border-outline/30 pt-3">
      <h3 className="text-sm font-bold text-on-surface">{t('record.title')}</h3>

      <div className="flex items-center gap-2">
        <span className="text-sm text-on-surface-variant">{t('record.bloodType')}</span>
        <select
          disabled={!canWrite}
          value={data?.patient?.bloodType ?? ''}
          onChange={(e) => setBloodType.mutate(e.target.value)}
          className={inputCls}
        >
          <option value="">—</option>
          {BLOOD_TYPES.map((bt) => <option key={bt} value={bt}>{bt}</option>)}
        </select>
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <span className="text-sm text-on-surface-variant">{t('record.emergency')}</span>
        <input
          disabled={!canWrite}
          value={emergency}
          onChange={(e) => setEmergencyValue(e.target.value)}
          placeholder={t('record.emergencyHint')}
          className={`${inputCls} flex-1`}
        />
        {canWrite && (
          <button
            type="button"
            disabled={setEmergency.isPending}
            onClick={() => setEmergency.mutate({ patientId, emergencyContact: emergency.trim() || null })}
            className={btnCls}
          >
            {t('record.save')}
          </button>
        )}
      </div>

      <AllergiesSection patientId={patientId} canWrite={canWrite} allergies={data?.allergies ?? []} />
      <ConditionsSection patientId={patientId} canWrite={canWrite} conditions={data?.conditions ?? []} />
      <FamilySection patientId={patientId} canWrite={canWrite} histories={data?.familyHistories ?? []} />
      <MedicationsSection patientId={patientId} />
      <AttachmentsSection patientId={patientId} canWrite={canWrite} attachments={data?.attachments ?? []} />
    </div>
  );
};

const MedicationsSection = ({ patientId }) => {
  const { t } = useTranslation('care');
  const query = usePatientMedications(patientId);
  const meds = query.data ?? [];
  return (
    <section className="flex flex-col gap-2">
      <h4 className="text-xs font-bold text-primary">{t('record.medications')}</h4>
      {query.isLoading && <p className="text-xs text-on-surface-variant">{t('common.loading')}</p>}
      {!query.isLoading && meds.length === 0 && <p className="text-xs text-on-surface-variant">{t('record.noMedications')}</p>}
      <ul className="flex flex-col gap-1">
        {meds.map((m, i) => (
          <li key={`${m.encounterId}-${i}`} className="flex items-center justify-between rounded-lg bg-surface px-2 py-1 text-sm">
            <span>
              <span className="font-bold">{m.drugName}</span>
              {m.dose ? ` · ${m.dose}` : ''}
              {m.frequency ? ` · ${m.frequency}` : ''}
            </span>
            <span className="text-xs text-on-surface-variant" dir="ltr">{formatJalali(m.issuedAt)}</span>
          </li>
        ))}
      </ul>
    </section>
  );
};

const AllergiesSection = ({ patientId, canWrite, allergies }) => {
  const { t } = useTranslation('care');
  const add = useAddAllergy(patientId);
  const remove = useRemoveAllergy(patientId);
  const [form, setForm] = useState({ substance: '', severity: 'mild' });

  const submit = async (e) => {
    e.preventDefault();
    if (form.substance.trim().length < 2) return;
    await add.mutateAsync({ substance: form.substance.trim(), severity: form.severity });
    setForm({ substance: '', severity: 'mild' });
  };

  return (
    <section className="flex flex-col gap-2">
      <h4 className="text-xs font-bold text-primary">{t('record.allergies')}</h4>
      {allergies.length === 0 && <p className="text-xs text-on-surface-variant">{t('record.noAllergies')}</p>}
      {allergies.map((a) => (
        <div key={a.id} className="flex items-center justify-between rounded-lg bg-surface px-2 py-1 text-sm">
          <span>
            <span className="font-bold">{a.substance}</span>
            <span className="mr-1 rounded bg-warning/15 px-1 text-xs text-warning">{t(`record.severity.${a.severity}`)}</span>
          </span>
          {canWrite && <button type="button" onClick={() => remove.mutate(a.id)} className={delCls}>{t('common.delete')}</button>}
        </div>
      ))}
      {canWrite && (
        <form onSubmit={submit} className="flex gap-2">
          <input value={form.substance} onChange={(e) => setForm((p) => ({ ...p, substance: e.target.value }))} placeholder={t('record.substance')} className={`${inputCls} flex-1`} />
          <select value={form.severity} onChange={(e) => setForm((p) => ({ ...p, severity: e.target.value }))} className={inputCls}>
            {['mild', 'moderate', 'severe'].map((s) => <option key={s} value={s}>{t(`record.severity.${s}`)}</option>)}
          </select>
          <button type="submit" disabled={add.isPending} className={btnCls}>{t('record.add')}</button>
        </form>
      )}
    </section>
  );
};

const ConditionsSection = ({ patientId, canWrite, conditions }) => {
  const { t } = useTranslation('care');
  const add = useAddCondition(patientId);
  const remove = useRemoveCondition(patientId);
  const [name, setName] = useState('');

  const submit = async (e) => {
    e.preventDefault();
    if (name.trim().length < 2) return;
    await add.mutateAsync({ name: name.trim() });
    setName('');
  };

  return (
    <section className="flex flex-col gap-2">
      <h4 className="text-xs font-bold text-primary">{t('record.conditions')}</h4>
      {conditions.length === 0 && <p className="text-xs text-on-surface-variant">{t('record.noConditions')}</p>}
      {conditions.map((c) => (
        <div key={c.id} className="flex items-center justify-between rounded-lg bg-surface px-2 py-1 text-sm">
          <span className="font-bold">{c.name}</span>
          {canWrite && <button type="button" onClick={() => remove.mutate(c.id)} className={delCls}>{t('common.delete')}</button>}
        </div>
      ))}
      {canWrite && (
        <form onSubmit={submit} className="flex gap-2">
          <input value={name} onChange={(e) => setName(e.target.value)} placeholder={t('record.conditionName')} className={`${inputCls} flex-1`} />
          <button type="submit" disabled={add.isPending} className={btnCls}>{t('record.add')}</button>
        </form>
      )}
    </section>
  );
};

const FamilySection = ({ patientId, canWrite, histories }) => {
  const { t } = useTranslation('care');
  const add = useAddFamilyHistory(patientId);
  const remove = useRemoveFamilyHistory(patientId);
  const [form, setForm] = useState({ relation: '', condition: '' });

  const submit = async (e) => {
    e.preventDefault();
    if (form.relation.trim().length < 2 || form.condition.trim().length < 2) return;
    await add.mutateAsync({ relation: form.relation.trim(), condition: form.condition.trim() });
    setForm({ relation: '', condition: '' });
  };

  return (
    <section className="flex flex-col gap-2">
      <h4 className="text-xs font-bold text-primary">{t('record.family')}</h4>
      {histories.length === 0 && <p className="text-xs text-on-surface-variant">{t('record.noFamily')}</p>}
      {histories.map((h) => (
        <div key={h.id} className="flex items-center justify-between rounded-lg bg-surface px-2 py-1 text-sm">
          <span><span className="font-bold">{h.relation}</span> · {h.condition}</span>
          {canWrite && <button type="button" onClick={() => remove.mutate(h.id)} className={delCls}>{t('common.delete')}</button>}
        </div>
      ))}
      {canWrite && (
        <form onSubmit={submit} className="flex gap-2">
          <input value={form.relation} onChange={(e) => setForm((p) => ({ ...p, relation: e.target.value }))} placeholder={t('record.relation')} className={`${inputCls} flex-1`} />
          <input value={form.condition} onChange={(e) => setForm((p) => ({ ...p, condition: e.target.value }))} placeholder={t('record.familyCondition')} className={`${inputCls} flex-1`} />
          <button type="submit" disabled={add.isPending} className={btnCls}>{t('record.add')}</button>
        </form>
      )}
    </section>
  );
};

const AttachmentsSection = ({ patientId, canWrite, attachments }) => {
  const { t } = useTranslation('care');
  const add = useAddAttachment(patientId);
  const remove = useRemoveAttachment(patientId);
  const [uploading, setUploading] = useState(false);

  const onFile = async (e) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setUploading(true);
    try {
      const res = await filesApi.upload(file, { visibility: 'private' });
      const mediaId = res?.data?.id ?? res?.id;
      if (mediaId) await add.mutateAsync({ mediaFileId: mediaId, kind: 'lab', title: file.name });
    } finally {
      setUploading(false);
      e.target.value = '';
    }
  };

  return (
    <section className="flex flex-col gap-2">
      <h4 className="text-xs font-bold text-primary">{t('record.attachments')}</h4>
      {attachments.length === 0 && <p className="text-xs text-on-surface-variant">{t('record.noAttachments')}</p>}
      {attachments.map((a) => (
        <div key={a.id} className="flex items-center justify-between rounded-lg bg-surface px-2 py-1 text-sm">
          <a href={fileUrl(a.mediaFileId)} target="_blank" rel="noreferrer" className="text-primary underline">
            {a.title || t(`record.kind.${a.kind}`)}
          </a>
          {canWrite && <button type="button" onClick={() => remove.mutate(a.id)} className={delCls}>{t('common.delete')}</button>}
        </div>
      ))}
      {canWrite && (
        <label className={`${btnCls} cursor-pointer text-center ${uploading || add.isPending ? 'opacity-50' : ''}`}>
          {uploading || add.isPending ? t('common.loading') : t('record.uploadAttach')}
          <input type="file" accept="image/*,application/pdf" onChange={onFile} className="hidden" disabled={uploading} />
        </label>
      )}
    </section>
  );
};
