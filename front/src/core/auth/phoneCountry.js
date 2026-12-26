import { STORAGE_KEYS } from '@/config/env';
import { storage } from '@/core/storage';
import { DEFAULT_COUNTRY, guessFromLocale, isKnownCountry } from '@/core/utils/phoneCountries';

/**
 * کشور پیش‌فرضِ ورودی موبایل — لایه‌ای و قابل تغییر توسط کاربر.
 *
 * اولویت حدس (اصولی‌ترین → عمومی‌ترین):
 *   ۱) انتخاب قبلی کاربر (localStorage) — همیشه برنده است.
 *   ۲) کشور حدس‌زده از IP (هدر پروکسی مورد اعتماد → /geo-country).
 *   ۳) منطقهٔ زبان مرورگر (fa-IR→IR، en-US→US).
 *   ۴) ایران (پیش‌فرض تاریخی برنامه).
 *
 * ⚠️ این فقط «پیش‌فرض» است؛ کاربر باید بتواند کشور را عوض کند (PhoneInput).
 * هیچ تصمیم امنیتی‌ای به این حدس گره نخورده است.
 */

export const getStoredCountry = () => {
  const stored = storage.get(STORAGE_KEYS.phoneCountry);
  return isKnownCountry(stored) ? stored : null;
};

export const setStoredCountry = (iso) => {
  if (isKnownCountry(iso)) storage.set(STORAGE_KEYS.phoneCountry, iso);
};

export const resolveDefaultCountry = (geoCountry) =>
  getStoredCountry() ??
  (isKnownCountry(geoCountry) ? geoCountry : null) ??
  guessFromLocale() ??
  DEFAULT_COUNTRY;