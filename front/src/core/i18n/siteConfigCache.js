import { STORAGE_KEYS } from '@/config/env';
import { storage } from '@/core/storage';

/**
 * آخرین پیکربندی سایت (زبان‌ها/کشورهای فعال + زبان پیش‌فرض) در localStorage.
 *
 * چرا نسخهٔ محلی لازم است: i18next قبل از اولین درخواست شبکه مقداردهی
 * می‌شود؛ بدون این کش، اگر ادمین فقط یک زبان را فعال کرده باشد صفحه یک‌بار
 * با زبان دیگر رندر و بعد عوض می‌شود. هوک `useSiteConfig` این کش را تازه
 * نگه می‌دارد و راه‌اندازی i18n آن را می‌خواند.
 */

const sanitize = (value) =>
  Array.isArray(value) ? value.filter((item) => typeof item === 'string' && item.length > 0) : [];

const pickDefaultLanguage = (value, languages) =>
  typeof value === 'string' && languages.includes(value) ? value : languages[0];

export const readSiteConfigCache = () => {
  const cached = storage.getJson(STORAGE_KEYS.siteConfig);
  const languages = sanitize(cached?.languages);

  if (!languages.length) return null;

  return {
    languages,
    countries: sanitize(cached?.countries),
    defaultLanguage: pickDefaultLanguage(cached?.defaultLanguage, languages),
  };
};

export const writeSiteConfigCache = (config) => {
  const languages = sanitize(config?.languages);

  if (!languages.length) return;

  storage.setJson(STORAGE_KEYS.siteConfig, {
    languages,
    countries: sanitize(config?.countries),
    defaultLanguage: pickDefaultLanguage(config?.defaultLanguage, languages),
  });
};
