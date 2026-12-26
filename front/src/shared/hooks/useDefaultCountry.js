import { useQuery } from '@tanstack/react-query';
import { publicApi } from '@/core/api/http';
import { QUERY_KEYS } from '@/core/api/queryKeys';
import { resolveDefaultCountry } from '@/core/auth/phoneCountry';
import { useSiteConfig } from '@/shared/hooks/useSiteConfig';

/**
 * کشور پیش‌فرضِ ورودی موبایل را برمی‌گرداند (ISO مثل 'IR').
 *
 * یک‌بار از `/geo-country` (هدر کشورِ پروکسی مورد اعتماد) می‌پرسد و با
 * انتخاب قبلی کاربر / زبان مرورگر / ایران ترکیب می‌کند. کش نامحدود است چون
 * کشورِ IP در یک نشست عوض نمی‌شود؛ `retry: false` تا در نبودِ پروکسی،
 * درخواست بی‌هوده تکرار نشود (حدسِ زبان/ایران جایگزین می‌شود).
 *
 * اگر ادمین فهرست کشورها را محدود کرده باشد، انتخاب قبلی/حدس بیرون از آن
 * فهرست به اولین کشور مجاز تبدیل می‌شود (فهرست خالی = همهٔ کشورها).
 *
 * ⚠️ خروجی فقط «پیش‌فرض» است؛ کاربر در PhoneInput آزاد است کشور را عوض کند.
 */
export const useDefaultCountry = () => {
  const { countries } = useSiteConfig();
  const query = useQuery({
    queryKey: QUERY_KEYS.site.geoCountry,
    queryFn: () => publicApi.get('/geo-country'),
    staleTime: Infinity,
    gcTime: Infinity,
    retry: false,
  });

  const resolved = resolveDefaultCountry(query.data?.country ?? null);

  if (!countries.length) return resolved;

  return countries.includes(resolved) ? resolved : countries[0];
};
