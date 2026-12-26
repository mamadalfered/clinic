import { afterEach, describe, expect, it, vi } from 'vitest';
import { render, screen, cleanup } from '@testing-library/react';

// i18n: کلید را برمی‌گرداند (بدون نیاز به بارگذاری namespace).
vi.mock('react-i18next', () => ({
  useTranslation: () => ({ t: (key) => key, i18n: { language: 'fa', resolvedLanguage: 'fa' } }),
}));

// هوک‌های داده mock — بیماران صفحه‌بندی‌شده ({items}) تا رگرسیون `.items` حفظ شود.
vi.mock('@/features/care/hooks/useCare', () => ({
  usePatients: () => ({ data: { items: [{ id: 'p1', fullName: 'بیمار یک' }], total: 1 } }),
  useDoctors: () => ({ data: [{ id: 'd1', fullName: 'دکتر یک' }] }),
  useWaitlist: () => ({
    data: [
      {
        id: 'w1',
        patientName: 'بیمار یک',
        doctorName: 'دکتر یک',
        preferredDateUtc: '1405-10-25',
        status: 'waiting',
        note: null,
      },
    ],
    isLoading: false,
  }),
  useAddWaitlist: () => ({ mutate: vi.fn(), isPending: false }),
  useSetWaitlistStatus: () => ({ mutate: vi.fn() }),
  useRemoveWaitlist: () => ({ mutate: vi.fn() }),
}));

import WaitlistPage from '@/features/care/pages/WaitlistPage';

describe('WaitlistPage', () => {
  afterEach(cleanup);

  it('renders the waitlist row without crashing when patients are paged', () => {
    render(<WaitlistPage />);
    // اگر patients به‌جای .data.items از .data استفاده شود، patients.map روی آبجکت throw می‌کند.
    expect(screen.getAllByText('بیمار یک').length).toBeGreaterThan(0);
  });
});
