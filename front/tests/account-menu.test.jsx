import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest';
import { render, screen, fireEvent } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';

vi.mock('react-i18next', () => ({ useTranslation: () => ({ t: (key) => key }) }));
vi.mock('@/core/auth/useAuth', () => ({
  useAuth: () => ({ isAuthenticated: true, user: { fullName: 'منشی' } }),
}));

const logoutMock = vi.fn();
vi.mock('@/core/auth/useLogout', () => ({
  useLogout: () => ({ logout: logoutMock, isPending: false }),
}));

import { AccountMenu } from '@/app/layout/AccountMenu';

describe('AccountMenu', () => {
  beforeEach(() => logoutMock.mockClear());
  afterEach(() => vi.restoreAllMocks());

  it('با کلیک روی «خروج از حساب»، تابع logout صدا زده می‌شود', () => {
    render(
      <MemoryRouter>
        <AccountMenu />
      </MemoryRouter>,
    );

    // باز کردن منوی حساب
    fireEvent.click(screen.getByLabelText('account.menuAria'));

    // کلیک روی دکمه خروج
    fireEvent.click(screen.getByText('account.logout'));

    expect(logoutMock).toHaveBeenCalledTimes(1);
  });
});
