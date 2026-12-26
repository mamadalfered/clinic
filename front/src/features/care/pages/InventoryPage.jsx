/* موجودی انبار — مسیر: /clinic/inventory.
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
import { MetricCard } from '@/shared/ui/MetricCard';
import { EmptyState } from '@/shared/ui/States';
import { formatNumber } from '@/core/utils/persianNumber';
import { useInventory, useCreateInventory, useAdjustStock } from '../hooks/useCare';

const CATEGORIES = ['medicine', 'consumable', 'equipment', 'other'];

export default function InventoryPage() {
  const { t } = useTranslation('care');
  const [filter, setFilter] = useState({ category: '', onlyLow: false });
  const [form, setForm] = useState({ name: '', category: 'medicine', unit: '', quantity: '', reorderLevel: '', note: '' });

  const listQuery = useInventory({ category: filter.category || undefined, onlyLow: filter.onlyLow || undefined });
  const create = useCreateInventory();
  const adjust = useAdjustStock();
  const query = { ...listQuery, create, adjust };
  const items = listQuery.data ?? [];
  const lowCount = items.filter((i) => i.isLow).length;

  const canSubmit = form.name.trim() && form.unit.trim() && form.quantity !== '' && form.reorderLevel !== '';

  const submit = () => {
    if (!canSubmit) return;
    query.create.mutate({
      name: form.name.trim(),
      category: form.category,
      unit: form.unit.trim(),
      quantity: Number(form.quantity),
      reorderLevel: Number(form.reorderLevel),
      note: form.note || null,
    });
    setForm({ name: '', category: 'medicine', unit: '', quantity: '', reorderLevel: '', note: '' });
  };

  const columns = useMemo(
    () => [
      { key: 'name', header: t('inventory.name'), render: (r) => <span className="font-semibold text-fg">{r.name}</span> },
      { key: 'category', header: t('inventory.category'), render: (r) => <Badge variant="neutral">{t(`inventory.categories.${r.category}`)}</Badge> },
      { key: 'quantity', header: t('inventory.quantity'), align: 'end', render: (r) => <span className="tabular-nums font-bold">{formatNumber(r.quantity)} <span className="text-xs font-normal text-fg-subtle">{r.unit}</span></span> },
      { key: 'reorderLevel', header: t('inventory.reorder'), align: 'end', render: (r) => <span className="tabular-nums text-fg-muted">{formatNumber(r.reorderLevel)}</span> },
      { key: 'status', header: t('inventory.status'), render: (r) => (r.isLow ? <Badge variant="danger" dot>{t('inventory.low')}</Badge> : <Badge variant="success" dot>{t('inventory.ok')}</Badge>) },
      {
        key: 'actions',
        header: '',
        align: 'end',
        render: (r) => (
          <div className="flex items-center justify-end gap-1">
            <Button size="sm" variant="ghost" onClick={() => query.adjust.mutate({ id: r.id, direction: 'in', amount: 1 })}>+۱</Button>
            <Button size="sm" variant="ghost" onClick={() => query.adjust.mutate({ id: r.id, direction: 'out', amount: 1 })}>−۱</Button>
          </div>
        ),
      },
    ],
    [t, query.adjust],
  );

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-5 p-4 md:p-6 lg:p-8">
      <PageHeader eyebrow={t('inventory.eyebrow')} title={t('inventory.title')} description={t('inventory.subtitle')} />

      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <MetricCard icon="inventory_2" label={t('inventory.total')} value={formatNumber(items.length)} tone="primary" />
        <MetricCard icon="warning" label={t('inventory.lowCount')} value={formatNumber(lowCount)} tone={lowCount ? 'danger' : 'success'} />
      </div>

      <Card>
        <CardHeader title={t('inventory.addTitle')} />
        <CardBody>
          <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-6 lg:items-end">
            <Field label={t('inventory.name')} className="lg:col-span-2">
              <Input value={form.name} onChange={(e) => setForm((p) => ({ ...p, name: e.target.value }))} />
            </Field>
            <Field label={t('inventory.category')}>
              <Select value={form.category} onChange={(e) => setForm((p) => ({ ...p, category: e.target.value }))}>
                {CATEGORIES.map((c) => (<option key={c} value={c}>{t(`inventory.categories.${c}`)}</option>))}
              </Select>
            </Field>
            <Field label={t('inventory.unit')}>
              <Input value={form.unit} onChange={(e) => setForm((p) => ({ ...p, unit: e.target.value }))} />
            </Field>
            <Field label={t('inventory.quantity')}>
              <Input type="number" min="0" step="any" value={form.quantity} onChange={(e) => setForm((p) => ({ ...p, quantity: e.target.value }))} />
            </Field>
            <Field label={t('inventory.reorder')}>
              <Input type="number" min="0" step="any" value={form.reorderLevel} onChange={(e) => setForm((p) => ({ ...p, reorderLevel: e.target.value }))} />
            </Field>
          </div>
          <div className="mt-4">
            <Button onClick={submit} disabled={!canSubmit || query.create.isPending}>{t('inventory.add')}</Button>
          </div>
        </CardBody>
      </Card>

      <Card className="overflow-hidden">
        <CardHeader
          title={t('inventory.listTitle')}
          action={
            <div className="flex items-center gap-2">
              <Select value={filter.category} onChange={(e) => setFilter((p) => ({ ...p, category: e.target.value }))} className="h-9">
                <option value="">{t('inventory.allCategories')}</option>
                {CATEGORIES.map((c) => (<option key={c} value={c}>{t(`inventory.categories.${c}`)}</option>))}
              </Select>
              <Button size="sm" variant={filter.onlyLow ? 'primary' : 'outline'} onClick={() => setFilter((p) => ({ ...p, onlyLow: !p.onlyLow }))}>
                {t('inventory.showLow')}
              </Button>
            </div>
          }
        />
        <CardBody className="p-0">
          <DataTable
            columns={columns}
            rows={items}
            loading={query.isLoading}
            striped
            empty={<EmptyState icon="inventory_2" title={t('inventory.empty')} />}
          />
        </CardBody>
      </Card>
    </div>
  );
}
