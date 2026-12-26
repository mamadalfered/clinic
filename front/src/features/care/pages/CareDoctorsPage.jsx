/* صفحهٔ «پزشکان و برنامهٔ حضور» — مسیر: /clinic/doctors.
   افزودن پزشک، انتخاب پزشک، و پنل برنامهٔ حضور + استثناها (DoctorSchedulePanel).
   مجوز: care.read / care.write. */
import { useState } from 'react';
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
import { SearchInput } from '@/shared/ui/SearchInput';
import { cn } from '@/core/utils/cn';
import { filterByQuery } from '@/core/utils/search';
import { useDebounce } from '@/core/utils/useDebounce';
import { useCreateDoctor, useDoctors, useSpecialtyOptions } from '../hooks/useCare';
import { DoctorSchedulePanel } from '../components/DoctorSchedulePanel';

const blankDoctor = () => ({ fullName: '', specialty: 'general', visitFee: '', medicalCode: '' });

export default function CareDoctorsPage() {
  const { t } = useTranslation('care');
  const { hasPermission } = useAuth();
  const canWrite = hasPermission(PERMISSIONS.CARE_WRITE);

  const [doctorForm, setDoctorForm] = useState(blankDoctor);
  const [error, setError] = useState('');
  const [selectedId, setSelectedId] = useState(null);
  const [query, setQuery] = useState('');
  const debounced = useDebounce(query);

  const doctorsQuery = useDoctors();
  const createDoctor = useCreateDoctor();
  const specialtyOptions = useSpecialtyOptions();
  const allDoctors = doctorsQuery.data ?? [];
  const doctors = filterByQuery(allDoctors, ['fullName', 'specialty', 'medicalCode'], debounced);

  const submitDoctor = async (event) => {
    event.preventDefault();
    setError('');
    if (doctorForm.fullName.trim().length < 3) return setError(t('doctors.name'));
    try {
      await createDoctor.mutateAsync({
        fullName: doctorForm.fullName.trim(),
        specialty: doctorForm.specialty,
        visitFee: Number(doctorForm.visitFee || 0),
        medicalCode: doctorForm.medicalCode.trim() || null,
      });
      setDoctorForm(blankDoctor());
    } catch {
      /* پیام سرور در toast است. */
    }
  };

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-5 p-4 md:p-6 lg:p-8">
      <PageHeader eyebrow={t('doctors.eyebrow')} title={t('doctors.title')} description={t('doctors.subtitle')} />

      <div className="grid gap-5 lg:grid-cols-[minmax(340px,380px)_1fr] lg:items-start">
        <Card className="overflow-hidden">
          <CardHeader title={t('doctors.title')} description={t('doctors.pickHint')} />
          <CardBody className="flex flex-col gap-3 p-3">
            <SearchInput value={query} onChange={setQuery} placeholder={t('common.search')} />
            {doctorsQuery.isLoading && <p className="p-2 text-sm text-fg-muted">{t('common.loading')}</p>}
            {!doctorsQuery.isLoading && doctors.length === 0 && (
              <EmptyState icon={<span className="material-symbols-outlined text-[28px]">person_search</span>} title={t('common.empty')} className="py-8" />
            )}
            <ul className="flex flex-col gap-1.5">
              {doctors.map((doctor) => (
                <li key={doctor.id}>
                  <button
                    type="button"
                    onClick={() => setSelectedId(doctor.id)}
                    className={cn(
                      'flex w-full items-center justify-between gap-2 rounded-xl border px-3 py-2.5 text-start text-sm transition-colors',
                      selectedId === doctor.id ? 'border-primary bg-primary-soft' : 'border-border bg-surface hover:bg-surface-2',
                    )}
                  >
                    <span className="min-w-0">
                      <span className="block truncate font-semibold text-fg">{doctor.fullName}</span>
                      <span className="block text-xs text-fg-muted">
                        {t(`doctors.specialties.${doctor.specialty}`)} · {formatNumber(doctor.visitFee)}
                      </span>
                    </span>
                    {!doctor.isActive && <Badge variant="danger">{t('doctors.inactive')}</Badge>}
                  </button>
                </li>
              ))}
            </ul>

            {canWrite && (
              <form onSubmit={submitDoctor} className="mt-1 flex flex-col gap-3 border-t border-border pt-3">
                <h2 className="text-sm font-bold text-fg">{t('doctors.add')}</h2>
                <Field label={t('doctors.name')} htmlFor="d-name" required>
                  <Input id="d-name" required value={doctorForm.fullName} onChange={(event) => setDoctorForm((prev) => ({ ...prev, fullName: event.target.value }))} />
                </Field>
                <Field label={t('doctors.specialty')} htmlFor="d-spec">
                  <Select id="d-spec" value={doctorForm.specialty} onChange={(event) => setDoctorForm((prev) => ({ ...prev, specialty: event.target.value }))}>
                    {specialtyOptions.map((opt) => <option key={opt.key} value={opt.key}>{opt.title || t(`doctors.specialties.${opt.key}`)}</option>)}
                  </Select>
                </Field>
                <div className="grid grid-cols-2 gap-3">
                  <Field label={t('doctors.visitFee')} htmlFor="d-fee">
                    <Input id="d-fee" type="number" min="0" value={doctorForm.visitFee} onChange={(event) => setDoctorForm((prev) => ({ ...prev, visitFee: event.target.value }))} />
                  </Field>
                  <Field label={t('doctors.medicalCode')} htmlFor="d-code">
                    <Input id="d-code" value={doctorForm.medicalCode} onChange={(event) => setDoctorForm((prev) => ({ ...prev, medicalCode: event.target.value }))} dir="ltr" />
                  </Field>
                </div>
                {error && <p role="alert" className="text-xs font-medium text-danger">{error}</p>}
                <Button type="submit" loading={createDoctor.isPending}>{t('common.save')}</Button>
              </form>
            )}
          </CardBody>
        </Card>

        <DoctorSchedulePanel doctorId={selectedId} canWrite={canWrite} />
      </div>
    </div>
  );
}
