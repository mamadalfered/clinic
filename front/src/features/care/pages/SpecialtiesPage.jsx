/* مدیریت کاتالوگ تخصص‌ها — مسیر: /clinic/specialties.
   افزودن/ویرایش/فعال‌غیرفعال/حذف تخصص. حذف فقط وقتی مجاز است که هیچ پزشک/خدمتی
   به آن متصل نباشد (وگرنه غیرفعال کن). مجوز: care.read / care.write. */
import { useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/core/auth/useAuth';
import { PERMISSIONS } from '@/core/access/permissions';
import { PageHeader } from '@/shared/ui/PageHeader';
import { Card, CardHeader, CardBody } from '@/shared/ui/Card';
import { DataTable } from '@/shared/ui/DataTable';
import { Badge } from '@/shared/ui/Badge';
import { Button } from '@/shared/ui/Button';
import { Field } from '@/shared/ui/Field';
import { Input } from '@/shared/ui/Input';
import { EmptyState } from '@/shared/ui/States';
import { ConfirmDialog } from '@/shared/ui/ConfirmDialog';
import {
  useSpecialties,
  useCreateSpecialty,
  useUpdateSpecialty,
  useDeleteSpecialty,
} from '../hooks/useCare';

const blankForm = () => ({ key: '', title: '', icon: '', sortOrder: 0, isActive: true });

export default function SpecialtiesPage() {
  const { t } = useTranslation('care');
  const { hasPermission } = useAuth();
  const canWrite = hasPermission(PERMISSIONS.CARE_WRITE);

  const [form, setForm] = useState(blankForm);
  const [editingId, setEditingId] = useState(null);
  const [showForm, setShowForm] = useState(false);
  const [error, setError] = useState('');
  const [deleteId, setDeleteId] = useState(null);

  const listQuery = useSpecialties();
  const createSpecialty = useCreateSpecialty();
  const updateSpecialty = useUpdateSpecialty();
  const deleteSpecialty = useDeleteSpecialty();

  const items = Array.isArray(listQuery.data) ? listQuery.data : [];
  const set = (key) => (event) =>
    setForm((prev) => ({
      ...prev,
      [key]: event.target.type === 'checkbox' ? event.target.checked : event.target.value,
    }));

  const startAdd = () => {
    setForm(blankForm());
    setEditingId(null);
    setError('');
    setShowForm(true);
  };

  const startEdit = (row) => {
    setForm({ key: row.key, title: row.title, icon: row.icon ?? '', sortOrder: row.sortOrder, isActive: row.isActive });
    setEditingId(row.id);
    setError('');
    setShowForm(true);
  };

  const submit = async (event) => {
    event.preventDefault();
    setError('');
    if (form.title.trim().length < 2) return setError(t('specialties.titleRequired'));
    if (!editingId && form.key.trim().length < 2) return setError(t('specialties.keyRequired'));

    try {
      if (editingId) {
        await updateSpecialty.mutateAsync({
          id: editingId,
          payload: { title: form.title.trim(), icon: form.icon.trim() || null, sortOrder: Number(form.sortOrder) || 0, isActive: form.isActive },
        });
      } else {
        await createSpecialty.mutateAsync({
          key: form.key.trim(),
          title: form.title.trim(),
          icon: form.icon.trim() || null,
          sortOrder: Number(form.sortOrder) || 0,
        });
      }
      setShowForm(false);
      setEditingId(null);
    } catch {
      /* پیام سرور در toast است. */
    }
  };

  const toggleActive = (row) =>
    updateSpecialty.mutateAsync({
      id: row.id,
      payload: { title: row.title, icon: row.icon ?? null, sortOrder: row.sortOrder, isActive: !row.isActive },
    });

  const confirmDelete = async () => {
    if (!deleteId) return;
    try {
      await deleteSpecialty.mutateAsync(deleteId);
    } finally {
      setDeleteId(null);
    }
  };

  const columns = [
    {
      key: 'title',
      header: t('specialties.title'),
      render: (row) => (
        <div className="flex items-center gap-2">
          {row.icon && <span className="material-symbols-outlined text-[20px] text-primary">{row.icon}</span>}
          <span className="font-semibold text-fg">{row.title}</span>
        </div>
      ),
    },
    { key: 'key', header: t('specialties.key'), render: (row) => <code className="rounded bg-surface-2 px-1.5 py-0.5 text-xs" dir="ltr">{row.key}</code> },
    { key: 'sortOrder', header: t('specialties.sort'), align: 'center', render: (row) => <span className="tabular-nums">{row.sortOrder}</span> },
    {
      key: 'status',
      header: t('specialties.status'),
      render: (row) => (row.isActive ? <Badge variant="success">{t('specialties.active')}</Badge> : <Badge variant="neutral">{t('specialties.inactive')}</Badge>),
    },
    {
      key: 'actions',
      header: '',
      align: 'end',
      render: (row) =>
        canWrite ? (
          <div className="flex items-center justify-end gap-1">
            <Button variant="ghost" size="sm" onClick={() => startEdit(row)}>{t('common.edit')}</Button>
            <Button variant="ghost" size="sm" onClick={() => toggleActive(row)} loading={updateSpecialty.isPending}>
              {row.isActive ? t('specialties.deactivate') : t('specialties.activate')}
            </Button>
            <Button variant="danger-ghost" size="sm" onClick={() => setDeleteId(row.id)}>{t('common.delete')}</Button>
          </div>
        ) : null,
    },
  ];

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-5 p-4 md:p-6 lg:p-8">
      <PageHeader
        eyebrow={t('specialties.eyebrow')}
        title={t('specialties.title2')}
        description={t('specialties.subtitle')}
        actions={canWrite && (
          <Button onClick={startAdd}>
            <span className="material-symbols-outlined text-[18px]">add</span>
            {t('specialties.add')}
          </Button>
        )}
      />

      {showForm && canWrite && (
        <Card>
          <CardHeader title={editingId ? t('specialties.edit') : t('specialties.add')} />
          <CardBody>
            <form onSubmit={submit} className="grid gap-3.5 sm:grid-cols-2">
              <Field label={t('specialties.key')} htmlFor="s-key" required hint={t('specialties.keyHint')}>
                <Input id="s-key" value={form.key} onChange={set('key')} disabled={Boolean(editingId)} dir="ltr" placeholder="derma" />
              </Field>
              <Field label={t('specialties.title')} htmlFor="s-title" required>
                <Input id="s-title" value={form.title} onChange={set('title')} />
              </Field>
              <Field label={t('specialties.icon')} htmlFor="s-icon" hint={t('specialties.iconHint')}>
                <Input id="s-icon" value={form.icon} onChange={set('icon')} dir="ltr" placeholder="face" />
              </Field>
              <Field label={t('specialties.sort')} htmlFor="s-sort">
                <Input id="s-sort" type="number" value={form.sortOrder} onChange={set('sortOrder')} />
              </Field>
              {editingId && (
                <label className="flex items-center gap-2 text-sm text-fg sm:col-span-2">
                  <input type="checkbox" checked={form.isActive} onChange={set('isActive')} className="h-4 w-4 accent-primary" />
                  {t('specialties.active')}
                </label>
              )}
              {error && <p role="alert" className="text-xs font-medium text-danger sm:col-span-2">{error}</p>}
              <div className="flex gap-2 sm:col-span-2">
                <Button type="submit" loading={createSpecialty.isPending || updateSpecialty.isPending}>{t('common.save')}</Button>
                <Button type="button" variant="ghost" onClick={() => { setShowForm(false); setEditingId(null); setError(''); }}>{t('common.cancel')}</Button>
              </div>
            </form>
          </CardBody>
        </Card>
      )}

      <Card className="overflow-hidden">
        <DataTable
          columns={columns}
          rows={items}
          loading={listQuery.isLoading}
          empty={<EmptyState icon={<span className="material-symbols-outlined text-[28px]">category</span>} title={t('common.empty')} className="py-10" />}
        />
      </Card>

      <ConfirmDialog
        open={Boolean(deleteId)}
        title={t('specialties.deleteTitle')}
        description={t('specialties.deleteBody')}
        confirmLabel={t('common.delete')}
        loading={deleteSpecialty.isPending}
        onConfirm={confirmDelete}
        onClose={() => setDeleteId(null)}
      />
    </div>
  );
}
