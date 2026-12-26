import i18n from '@/core/i18n';
import { DEFAULT_LANGUAGE, getLanguageMeta, isSupportedLanguage } from '@/core/i18n/languages';

/**
 * عدد و ارقام فارسی.
 *
 * ⚠️ قاعده: داده‌ها همیشه با ارقام لاتین ذخیره/ارسال می‌شوند و فقط در
 * «نمایش» فارسی می‌شوند. اگر ورودی کاربر را فارسی ذخیره کنی، مقایسه و
 * مرتب‌سازی و اعتبارسنجی سرور می‌شکند.
 *
 * ⚠️ زبان فعال از i18next خوانده می‌شود (`languages.json`): برای `fa` رفتار
 * قبلی (ارقام فارسی، جداکنندهٔ فارسی، «تومان») دست‌نخورده می‌ماند؛ برای زبان
 * دیگر ارقام/قالب همان زبان (`meta.intl`) استفاده می‌شود. هیچ پارامتر جدیدی
 * به امضای توابع اضافه نشده است.
 */

const PERSIAN_DIGITS = ['۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹'];
const ARABIC_DIGITS = ['٠', '١', '٢', '٣', '٤', '٥', '٦', '٧', '٨', '٩'];

const currentLanguage = () =>
  isSupportedLanguage(i18n.language) ? i18n.language : DEFAULT_LANGUAGE;

const currentMeta = () => getLanguageMeta(currentLanguage());

/** آیا زبان فعال ارقام فارسی می‌خواهد؟ (فقط نمایش، نه ذخیره) */
const usesPersianDigits = () => currentMeta().digits === 'fa';

/**
 * ارقام نمایشی متناسب با زبان فعال — برای `fa` ارقام فارسی و برای زبان‌های
 * دیگر (مثل `en`) ارقام لاتین بدون تغییر. نام تابع برای سازگاری با فراخوانی‌های
 * موجود حفظ شده است.
 */
export const toPersianDigits = (value) => {
  const text = String(value ?? '');
  return usesPersianDigits()
    ? text.replace(/[0-9]/g, (digit) => PERSIAN_DIGITS[Number(digit)])
    : text;
};

export const toEnglishDigits = (value) =>
  String(value ?? '')
    .replace(/[۰-۹]/g, (digit) => String(PERSIAN_DIGITS.indexOf(digit)))
    .replace(/[٠-٩]/g, (digit) => String(ARABIC_DIGITS.indexOf(digit)));

/** ارقام متناسب با زبان فعال — `fa` همان ارقام فارسی قبلی. */
export const toLocalizedDigits = (value) =>
  usesPersianDigits() ? toPersianDigits(value) : String(value ?? '');

/** حذف جداکننده‌ها و تبدیل ارقام — برای خواندن ورودی فرم. */
export const parseNumber = (value) => {
  const normalized = toEnglishDigits(value).replace(/[,\s٬]/g, '');
  const number = Number(normalized);
  return Number.isFinite(number) ? number : null;
};

const formatterCache = new Map();

const getFormatter = (options) => {
  const locale = currentMeta().intl;
  const key = `${locale}|${JSON.stringify(options)}`;
  if (!formatterCache.has(key)) {
    formatterCache.set(key, new Intl.NumberFormat(locale, options));
  }
  return formatterCache.get(key);
};

/** قالب‌بندی عدد با گروه‌بندی سه‌رقمی فارسی. */
export const formatNumber = (value, { maximumFractionDigits = 0, minimumFractionDigits = 0 } = {}) => {
  if (value === null || value === undefined || value === '') return '—';

  const number = typeof value === 'number' ? value : Number(value);
  if (!Number.isFinite(number)) return '—';

  return getFormatter({ maximumFractionDigits, minimumFractionDigits }).format(number);
};

/** مبلغ + واحد پول (پیش‌فرض: تومان / Toman بر اساس زبان فعال). */
export const formatCurrency = (value, currency) => {
  if (value === null || value === undefined || value === '') return '—';
  const unit = currency ?? i18n.t('currency.toman', { ns: 'common' });
  return `${formatNumber(value)} ${unit}`;
};

export const formatPercent = (value, fractionDigits = 0) => {
  const number = Number(value);
  if (!Number.isFinite(number)) return '—';
  return `${formatNumber(number, { maximumFractionDigits: fractionDigits })}${i18n.t('percent', { ns: 'common' })}`;
};
