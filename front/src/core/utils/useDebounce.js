import { useEffect, useState } from 'react';

/** مقدار debounced یک input (پیش‌فرض ۲۵۰ms) برای جستجوی زنده. */
export const useDebounce = (value, delay = 250) => {
  const [debounced, setDebounced] = useState(value);
  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delay);
    return () => clearTimeout(timer);
  }, [value, delay]);
  return debounced;
};
