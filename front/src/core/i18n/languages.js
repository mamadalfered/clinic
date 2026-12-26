import registry from './languages.json';

/**
 * رجیستری زبان‌ها — تنها جایی که برای افزودن زبان جدید کد دست می‌خورد.
 *
 * ⚠️ برای زبان جدید: پوشهٔ `locales/<code>` را از `en` کپی و ترجمه کن، سپس
 * یک ورودی در `languages.json` اضافه کن. `dir` این‌جا تعیین می‌کند کل برنامه
 * RTL یا LTR شود؛ `dir` را در هیچ کامپوننتی دستی نگذار.
 * راهنمای کامل: `front/docs/I18N.md`.
 */

export const LANGUAGES = registry.items;

export const DEFAULT_LANGUAGE = registry.default;

export const FALLBACK_LANGUAGE = registry.fallback;

export const LANGUAGE_CODES = Object.keys(LANGUAGES);

export const isSupportedLanguage = (code) => Boolean(LANGUAGES[code]);

export const getLanguageMeta = (code) => LANGUAGES[code] ?? LANGUAGES[DEFAULT_LANGUAGE];

export const isRtl = (code) => getLanguageMeta(code).dir === 'rtl';

/** زبان‌هایی که در منوی انتخاب نمایش داده می‌شوند (فقط ترجمهٔ بازبینی‌شده). */
export const selectableLanguages = () =>
  LANGUAGE_CODES.filter((code) => LANGUAGES[code].status === 'ready');
