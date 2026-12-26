import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest';
import { render, screen } from '@testing-library/react';

// مرز خطا برای متن از i18n استفاده می‌کند؛ در تست فقط کلید را برمی‌گردانیم.
vi.mock('react-i18next', () => ({ useTranslation: () => ({ t: (key) => key }) }));

import { ErrorBoundary } from '@/app/ErrorBoundary';

const Child = ({ fail }) => {
  if (fail) throw new Error('boom');
  return <span>child-ok</span>;
};

describe('ErrorBoundary', () => {
  let consoleError;
  beforeEach(() => {
    consoleError = vi.spyOn(console, 'error').mockImplementation(() => {});
  });
  afterEach(() => consoleError.mockRestore());

  it('نمایش fallback هنگام خطای رندر', () => {
    render(
      <ErrorBoundary resetKey="/a">
        <Child fail />
      </ErrorBoundary>,
    );
    expect(screen.getByText('errorBoundary.title')).toBeInTheDocument();
  });

  it('با تغییر resetKey (ناوبری/Back) از حالت خطا خارج می‌شود', () => {
    const { rerender } = render(
      <ErrorBoundary resetKey="/reports">
        <Child fail />
      </ErrorBoundary>,
    );
    expect(screen.getByText('errorBoundary.title')).toBeInTheDocument();

    // کاربر به مسیر دیگری برمی‌گردد و آن صفحه سالم است.
    rerender(
      <ErrorBoundary resetKey="/doctors">
        <Child fail={false} />
      </ErrorBoundary>,
    );
    expect(screen.getByText('child-ok')).toBeInTheDocument();
  });
});
