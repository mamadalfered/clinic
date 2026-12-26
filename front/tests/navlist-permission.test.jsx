import { describe, it, expect, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';

// NavList از useTranslation('shell') استفاده می‌کند؛ در تست کلید را برمی‌گردانیم.
vi.mock('react-i18next', () => ({ useTranslation: () => ({ t: (key) => key }) }));

import { NavList } from '@/app/layout/site/NavList';

const items = [
  { href: '/clinic/appointments', icon: 'calendar_month', labelKey: 'nav.appointments' },
  { href: '/clinic/reports', icon: 'insights', labelKey: 'nav.reports', permission: 'reports.read' },
  { href: '/clinic/billing', icon: 'account_balance', labelKey: 'nav.billing', permission: 'billing.read' },
  { href: '/clinic/inventory', icon: 'inventory_2', labelKey: 'nav.inventory', anyPermissions: ['inventory.read', 'care.read'] },
];

const renderList = (hasPermission) =>
  render(
    <MemoryRouter>
      <NavList title="ops" items={items} hasPermission={hasPermission} />
    </MemoryRouter>,
  );

describe('NavList — فیلتر بر اساس مجوز', () => {
  it('آیتم بدون hasPermission (fail-open) همه را نشان می‌دهد', () => {
    renderList(null);
    expect(screen.getByText('nav.reports')).toBeInTheDocument();
    expect(screen.getByText('nav.billing')).toBeInTheDocument();
  });

  it('پزشک (بدون reports/billing) فقط آیتم‌های مجازش را می‌بیند', () => {
    // پزشک: care.read دارد، reports.read/billing.read ندارد.
    renderList((p) => p === 'care.read');
    expect(screen.getByText('nav.appointments')).toBeInTheDocument();
    expect(screen.queryByText('nav.reports')).not.toBeInTheDocument();
    expect(screen.queryByText('nav.billing')).not.toBeInTheDocument();
    // inventory با anyPermissions: care.read کافی است.
    expect(screen.getByText('nav.inventory')).toBeInTheDocument();
  });

  it('مدیر (همه مجوزها) همه را می‌بیند', () => {
    renderList(() => true);
    expect(screen.getByText('nav.reports')).toBeInTheDocument();
    expect(screen.getByText('nav.billing')).toBeInTheDocument();
    expect(screen.getByText('nav.inventory')).toBeInTheDocument();
  });
});
