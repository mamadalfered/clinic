/* صفحهٔ «بیماران» پذیرش — مسیر: /clinic/patients.
   جست‌وجو/ثبت بیمار + نمای جزئیات (تاریخچه/پرونده/بالینی/تخصصی).
   مجوز: care.read برای فهرست، care.write برای ثبت. */
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/core/auth/useAuth';
import { PERMISSIONS } from '@/core/access/permissions';
import { formatJalaliDateTime } from '@/core/utils/date';
import { PageHeader } from '@/shared/ui/PageHeader';
import { Card, CardHeader, CardBody } from '@/shared/ui/Card';
import { Badge } from '@/shared/ui/Badge';
import { Button } from '@/shared/ui/Button';
import { Field } from '@/shared/ui/Field';
import { Input, Select, Textarea } from '@/shared/ui/Input';
import { DataTable } from '@/shared/ui/DataTable';
import { EmptyState } from '@/shared/ui/States';
import { usePatients, usePatientHistory, useCreatePatient } from '../hooks/useCare';
import { PatientClinicalPanel } from '../components/PatientClinicalPanel';
import { PatientRecordPanel } from '../components/PatientRecordPanel';
import { SpecialtyPanel } from '../components/SpecialtyPanel';

const blankForm = () => ({ fullName: '', mobile: '', nationalCode: '', gender: '', note: '' });

export default function CarePatientsPage() {
  const { t } = useTranslation('care');
  const { hasPermission } = useAuth();
  const canWrite = hasPermission(PERMISSIONS.CARE_WRITE);

  const [search, setSearch] = useState('');
  const [selectedId, setSelectedId] = useState(null);
  const [showForm, setShowForm] = useState(false);
  const [form, setForm] = useState(blankForm);
  const [error, setError] = useState('');

  const patientsQuery = usePatients({ search: search.trim() || undefined, pageSize: 50 });
  const historyQuery = usePatientHistory(selectedId);
  const createPatient = useCreatePatient();

  const patients = patientsQuery.data?.items ?? [];
  const set = (key) => (event) => setForm((prev) => ({ ...prev, [key]: event.target.value }));

  const submit = async (event) => {
    event.preventDefault();
    setError('');
    if (form.fullName.trim().length < 3) return setError(t('patients.name'));
    if (form.mobile.trim().length !== 11) return setError(t('patients.mobile'));
    try {
      await createPatient.mutateAsync({
        fullName: form.fullName.trim(),
        mobile: form.mobile.trim(),
        nationalCode: form.nationalCode.trim() || null,
        gender: form.gender || null,
        note: form.note.trim() || null,
      });
      setForm(blankForm());
      setShowForm(false);
    } catch {
      /* پیام خطای سرور در toast است. */
    }
  };

  const history = historyQuery.data;

  const columns = [
    { key: 'fullName', header: t('patients.name'), render: (r) => <span className="font-semibold text-fg">{r.fullName}</span> },
    { key: 'mobile', header: t('patients.mobile'), render: (r) => <span dir="ltr" className="tabular-nums text-fg-muted">{r.mobile}</span> },
    { key: 'nationalCode', header: t('patients.nationalCode'), render: (r) => <span dir="ltr" className="text-fg-muted">{r.nationalCode ?? '—'}</span> },
  ];

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-5 p-4 md:p-6 lg:p-8">
      <PageHeader
        eyebrow={t('patients.eyebrow')}
        title={t('patients.title')}
        description={t('patients.subtitle')}
        actions={
          canWrite && (
            <Button onClick={() => setShowForm((open) => !open)}>
              <span className="material-symbols-outlined text-[18px]">{showForm ? 'close' : 'person_add'}</span>
              {showForm ? t('common.cancel') : t('patients.add')}
            </Button>
          )
        }
      />

      {showForm && canWrite && (
        <Card>
          <CardHeader title={t('patients.add')} />
          <CardBody>
            <form onSubmit={submit} className="grid gap-3.5 sm:grid-cols-2">
              <Field label={t('patients.name')} htmlFor="p-name" required>
                <Input id="p-name" required value={form.fullName} onChange={set('fullName')} />
              </Field>
              <Field label={t('patients.mobile')} htmlFor="p-mobile" required>
                <Input id="p-mobile" required inputMode="numeric" maxLength={11} value={form.mobile} onChange={set('mobile')} dir="ltr" />
              </Field>
              <Field label={t('patients.nationalCode')} htmlFor="p-code">
                <Input id="p-code" maxLength={10} value={form.nationalCode} onChange={set('nationalCode')} dir="ltr" />
              </Field>
              <Field label={t('patients.gender')} htmlFor="p-gender">
                <Select id="p-gender" value={form.gender} onChange={set('gender')}>
                  <option value="">—</option>
                  <option value="male">{t('patients.male')}</option>
                  <option value="female">{t('patients.female')}</option>
                </Select>
              </Field>
              <Field label={t('patients.note')} htmlFor="p-note" className="sm:col-span-2">
                <Textarea id="p-note" rows={2} value={form.note} onChange={set('note')} />
              </Field>
              {error && <p role="alert" className="text-xs font-medium text-danger sm:col-span-2">{error}</p>}
              <div className="flex gap-2 sm:col-span-2">
                <Button type="submit" loading={createPatient.isPending}>{t('common.save')}</Button>
                <Button type="button" variant="ghost" onClick={() => { setShowForm(false); setError(''); }}>{t('common.cancel')}</Button>
              </div>
            </form>
          </CardBody>
        </Card>
      )}

      <div className="grid gap-5 lg:grid-cols-[1.3fr_1fr] lg:items-start">
        <Card className="overflow-hidden">
          <CardHeader
            title={t('patients.title')}
            action={
              <Input
                value={search}
                onChange={(event) => setSearch(event.target.value)}
                placeholder={t('common.search')}
                className="w-48 sm:w-64"
              />
            }
          />
          <DataTable
            columns={columns}
            rows={patients}
            loading={patientsQuery.isLoading}
            onRowClick={(row) => setSelectedId(row.id)}
            empty={<EmptyState title={t('common.empty')} className="py-10" />}
          />
        </Card>

        <Card className="overflow-hidden">
          <CardHeader title={t('patients.history')} />
          <CardBody className="flex flex-col gap-3">
            {!selectedId && <EmptyState icon={<span className="material-symbols-outlined text-[28px]">touch_app</span>} title={t('patients.selectHint')} className="py-8" />}
            {selectedId && historyQuery.isLoading && <p className="text-sm text-fg-muted">{t('common.loading')}</p>}

            {history && (
              <>
                <div className="flex items-center justify-between">
                  <p className="text-base font-bold text-fg">{history.patient.fullName}</p>
                  <span className="text-sm text-fg-muted" dir="ltr">{history.patient.mobile}</span>
                </div>

                {history.appointments.length === 0 ? (
                  <p className="text-sm text-fg-muted">{t('common.empty')}</p>
                ) : (
                  <div className="flex flex-col gap-2">
                    {history.appointments.map((item) => (
                      <div key={item.id} className="flex items-center justify-between rounded-xl border border-border bg-surface px-3 py-2 text-sm">
                        <div>
                          <p className="font-semibold text-fg">{item.doctorName}</p>
                          <p className="text-xs text-fg-muted">{formatJalaliDateTime(item.startAtUtc)}</p>
                        </div>
                        <Badge variant="neutral">{t(`appointments.statusLabels.${item.status}`)}</Badge>
                      </div>
                    ))}
                  </div>
                )}

                <PatientClinicalPanel patientId={selectedId} canWrite={canWrite} />
                <PatientRecordPanel patientId={selectedId} canWrite={canWrite} />
                <SpecialtyPanel patientId={selectedId} canWrite={canWrite} />
              </>
            )}
          </CardBody>
        </Card>
      </div>
    </div>
  );
}
