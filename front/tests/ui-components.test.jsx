import { describe, it, expect, vi } from 'vitest';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Button } from '@/shared/ui/Button';
import { Badge } from '@/shared/ui/Badge';

describe('Button — رفتار کلیدی UI', () => {
  it('متن را رندر می‌کند و پیش‌فرض type=button است', () => {
    render(<Button>ذخیره</Button>);
    const button = screen.getByRole('button', { name: 'ذخیره' });
    expect(button).toHaveAttribute('type', 'button');
  });

  it('در حالت loading غیرفعال و aria-busy می‌شود', () => {
    render(<Button loading>در حال ذخیره</Button>);
    const button = screen.getByRole('button');
    expect(button).toBeDisabled();
    expect(button).toHaveAttribute('aria-busy', 'true');
  });

  it('onDisabled کلیک را صدا نمی‌زند و روی فعال صدا می‌زند', async () => {
    const onClick = vi.fn();
    const { rerender } = render(<Button onClick={onClick}>بزن</Button>);
    await userEvent.click(screen.getByRole('button'));
    expect(onClick).toHaveBeenCalledTimes(1);

    onClick.mockClear();
    rerender(<Button onClick={onClick} disabled>بزن</Button>);
    await userEvent.click(screen.getByRole('button')).catch(() => {});
    expect(onClick).not.toHaveBeenCalled();
  });
});

describe('Badge — رندر ساده', () => {
  it('متن را نمایش می‌دهد', () => {
    render(<Badge dot>فعال</Badge>);
    expect(screen.getByText('فعال')).toBeInTheDocument();
  });
});
