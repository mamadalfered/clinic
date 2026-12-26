import { useEffect, useState } from 'react';

/**
 * مقدار تأخیری — برای جست‌وجوی «همراه با تایپ» بدون شلیک یک درخواست
 * برای هر کلید.
 *
 * ⚠️ تأخیر ۴۰۰ms: کمتر از آن، برای تایپ فارسی هنوز درخواست زیاد می‌فرستد؛
 * بیشتر از آن، کاربر فکر می‌کند جست‌وجو کار نمی‌کند.
 */
export const useDebouncedValue = (value, delay = 400) => {
  const [debounced, setDebounced] = useState(value);

  useEffect(() => {
    const timer = window.setTimeout(() => setDebounced(value), delay);
    return () => window.clearTimeout(timer);
  }, [value, delay]);

  return debounced;
};
