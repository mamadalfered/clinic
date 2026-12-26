/* صفحهٔ مالی/صندوق — مسیر: /clinic/billing.
   انتخاب بیمار، صدور فاکتور از خدمت، ثبت پرداخت، و مدیریت هزینه‌ها.
   مجوز: care.read / care.write. */
import { useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/core/auth/useAuth';
import { PERMISSIONS } from '@/core/access/permissions';
import { formatJalaliDateTime } from '@/core/utils/date';
import { formatNumber } from '@/core/utils/persianNumber';
import { PageHeader } from '@/shared/ui/PageHeader';
import { Card, CardHeader, CardBody } from '@/shared/ui/Card';
import { Badge } from '@/shared/ui/Badge';
import { Button } from '@/shared/ui/Button';
import { Field } from '@/shared/ui/Field';
import { Input, Select } from '@/shared/ui/Input';
import { EmptyState } from '@/shared/ui/States';
import {
  useAddExpense,
  useCreateInvoice,
  useExpenses,
  usePatients,
  usePatientInvoices,
  useRecordPayment,
  useServices,
} from '../hooks/useCare';

const INVOICE_TONE = { paid: 'success', partiallyPaid: 'warning', issued: 'info', cancelled: 'danger' };

export default function BillingPage() {
  const { t } = useTranslation('care');
  const { hasPermission } = useAuth();
  const canWrite = hasPermission(PERMISSIONS.CARE_WRITE);

  const [search, setSearch] = useState('');
  const [patientId, setPatientId] = useState(null);
  const [serviceId, setServiceId] = useState('');
  const [payFor, setPayFor] = useState(null);
  const [payAmount, setPayAmount] = useState('');
  const [expense, setExpense] = useState({ category: '', amount: '', description: '' });

  const patientsQuery = usePatients({ search: search.trim() || undefined, pageSize: 20 });
  const servicesQuery = useServices({ onlyActive: true });
  const invoicesQuery = usePatientInvoices(patientId);
  const expensesQuery = useExpenses();

  const createInvoice = useCreateInvoice(patientId);
  const recordPayment = useRecordPayment(patientId);
  const addExpense = useAddExpense();

  const patients = patientsQuery.data?.items ?? [];
  const services = servicesQuery.data ?? [];
  const invoices = Array.isArray(invoicesQuery.data) ? invoicesQuery.data : [];
  const expenses = Array.isArray(expensesQuery.data) ? expensesQuery.data : [];
  const serviceById = useMemo(() => Object.fromEntries(services.map((s) => [s.id, s])), [services]);

  const submitInvoice = async (event) => {
    event.preventDefault();
    if (!patientId || !serviceId) return;
    await createInvoice.mutateAsync({ serviceId, discount: 0 });
    setServiceId('');
  };

  const submitPayment = async (invoice) => {
    const amount = Number(payAmount);
    if (!amount || amount <= 0) return;
    await recordPayment.mutateAsync({ invoiceId: invoice.id, amount, method: 'cash' });
    setPayFor(null);
    setPayAmount('');
  };

  const submitExpense = async (event) => {
    event.preventDefault();
    if (!expense.category.trim() || !Number(expense.amount)) return;
    await addExpense.mutateAsync({
      category: expense.category.trim(),
      amount: Number(expense.amount),
      description: expense.description.trim() || null,
    });
    setExpense({ category: '', amount: '', description: '' });
  };

  return (
    <div className="mx-auto flex w-full max-w-[1400px] flex-col gap-5 p-4 md:p-6 lg:p-8">
      <PageHeader eyebrow={t('billing.eyebrow')} title={t('billing.title')} description={t('billing.subtitle')} />

      <div className="grid gap-5 lg:grid-cols-2 lg:items-start">
        <Card className="overflow-hidden">
          <CardHeader title={t('billing.patient')} />
          <CardBody className="flex flex-col gap-3">
            <Input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={t('common.search')} />
            <Select value={patientId ?? ''} onChange={(e) => setPatientId(e.target.value || null)}>
              <option value="">—</option>
              {patients.map((p) => <option key={p.id} value={p.id}>{p.fullName} ({p.mobile})</option>)}
            </Select>

            {patientId && canWrite && (
              <form onSubmit={submitInvoice} className="flex items-end gap-2">
                <Field label={t('billing.service')} htmlFor="b-service" className="flex-1">
                  <Select id="b-service" value={serviceId} onChange={(e) => setServiceId(e.target.value)}>
                    <option value="">—</option>
                    {services.map((s) => <option key={s.id} value={s.id}>{s.name} ({formatNumber(s.price)})</option>)}
                  </Select>
                </Field>
                <Button type="submit" loading={createInvoice.isPending}>{t('billing.createInvoice')}</Button>
              </form>
            )}

            {patientId && (
              <div className="flex flex-col gap-2">
                {invoices.length === 0 && <p className="text-sm text-fg-muted">{t('billing.noInvoices')}</p>}
                {invoices.map((inv) => (
                  <div key={inv.id} className="rounded-xl border border-border bg-surface p-3">
                    <div className="flex items-center justify-between">
                      <span className="font-bold text-fg" dir="ltr">{inv.number}</span>
                      <Badge variant={INVOICE_TONE[inv.status] ?? 'neutral'}>{t(`billing.status.${inv.status}`)}</Badge>
                    </div>
                    <p className="mt-1 text-sm text-fg-muted">{serviceById[inv.items?.[0]?.serviceId]?.name ?? inv.items?.[0]?.description ?? ''}</p>
                    <p className="mt-1 text-sm text-fg">
                      {t('billing.total')}: <span className="font-bold tabular-nums">{formatNumber(inv.total)}</span>
                      <span className="mx-2 text-fg-subtle">·</span>
                      {t('billing.remaining')}: <span className="font-bold tabular-nums">{formatNumber(inv.remaining)}</span>
                    </p>

                    {canWrite && inv.status !== 'paid' && (
                      payFor === inv.id ? (
                        <div className="mt-2 flex items-center gap-2">
                          <Input type="number" min="1" value={payAmount} onChange={(e) => setPayAmount(e.target.value)} placeholder={String(inv.remaining)} className="w-28" />
                          <Button size="sm" onClick={() => submitPayment(inv)} loading={recordPayment.isPending}>{t('billing.pay')}</Button>
                          <Button size="sm" variant="ghost" onClick={() => setPayFor(null)}>{t('common.cancel')}</Button>
                        </div>
                      ) : (
                        <Button size="sm" variant="outline" className="mt-2" onClick={() => { setPayFor(inv.id); setPayAmount(String(inv.remaining)); }}>
                          {t('billing.recordPayment')}
                        </Button>
                      )
                    )}
                  </div>
                ))}
              </div>
            )}
          </CardBody>
        </Card>

        <Card className="overflow-hidden">
          <CardHeader title={t('billing.expenses')} />
          <CardBody className="flex flex-col gap-3">
            {canWrite && (
              <form onSubmit={submitExpense} className="grid grid-cols-2 gap-2">
                <Input value={expense.category} onChange={(e) => setExpense((p) => ({ ...p, category: e.target.value }))} placeholder={t('billing.expenseCategory')} />
                <Input type="number" min="1" value={expense.amount} onChange={(e) => setExpense((p) => ({ ...p, amount: e.target.value }))} placeholder={t('billing.amount')} />
                <Input value={expense.description} onChange={(e) => setExpense((p) => ({ ...p, description: e.target.value }))} placeholder={t('billing.description')} className="col-span-2" />
                <Button type="submit" loading={addExpense.isPending} className="col-span-2">{t('billing.addExpense')}</Button>
              </form>
            )}
            {expenses.length === 0 ? (
              <EmptyState icon={<span className="material-symbols-outlined text-[28px]">receipt_long</span>} title={t('common.empty')} className="py-8" />
            ) : (
              <ul className="flex flex-col gap-1.5">
                {expenses.map((ex) => (
                  <li key={ex.id} className="flex items-center justify-between rounded-xl border border-border bg-surface px-3 py-2 text-sm">
                    <span className="min-w-0 truncate"><span className="font-semibold text-fg">{ex.category}</span>{ex.description ? <span className="text-fg-muted"> — {ex.description}</span> : ''}</span>
                    <span className="shrink-0 text-xs text-fg-muted tabular-nums">{formatNumber(ex.amount)} · {formatJalaliDateTime(ex.spentAt)}</span>
                  </li>
                ))}
              </ul>
            )}
          </CardBody>
        </Card>
      </div>
    </div>
  );
}
