// تنظیمات مشترک قبل از هر تست: matcherهای jest-dom + پاک‌سازی پس از هر تست.
import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach } from 'vitest';

afterEach(() => {
  cleanup();
});
