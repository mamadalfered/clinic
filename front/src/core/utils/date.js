import i18n from '@/core/i18n';
import { DEFAULT_LANGUAGE, getLanguageMeta, isSupportedLanguage } from '@/core/i18n/languages';
import {
  gregorianToJalaliString,
  isJalaliString,
  jalaliToGregorian,
  normalizeJalali,
  toEnglishDigits,
  toPersianDigits,
} from '@/core/utils/jalali';

/**
 * تاریخ و زمان — تقویم و ارقام بر اساس زبان فعال (`languages.json`).
 *
 * ⚠️ سرور UTC می‌فرستد؛ نمایش باید به وقت محلی کاربر باشد. اگر رشتهٔ ISO
 * بدون منطقه بفرستی، مرورگر آن را UTC فرض می‌کند و ممکن است یک روز جابه‌جا
 * شود. همهٔ توابع این‌جا ورودی ISO با Z یا عدد میلی‌ثانیه می‌گیرند.
 *
 * ⚠️ برای `fa` رفتار قبلی (شمسی + ارقام فارسی + Asia/Tehran) عیناً حفظ
 * می‌شود؛ زبان دیگر تقویم/ارقام خودش را از `meta` می‌گیرد (`en` → میلادی و
 * ارقام لاتین). هیچ پارامتری به امضای توابع اضافه نشده است.
 */

const currentLanguage = () =>
  isSupportedLanguage(i18n.language) ? i18n.language : DEFAULT_LANGUAGE;

const currentMeta = () => getLanguageMeta(currentLanguage());

/** `fa-IR` + `calendar=persian` → دقیقاً همان `fa-IR-u-ca-persian` قبلی. */
const localeOf = (meta) => `${meta.intl}-u-ca-${meta.calendar}`;

const dateFormatterCache = new Map();

const getDateFormatter = (options) => {
  const locale = localeOf(currentMeta());
  const key = `${locale}|${JSON.stringify(options)}`;

  if (!dateFormatterCache.has(key)) {
    dateFormatterCache.set(
      key,
      new Intl.DateTimeFormat(locale, { timeZone: 'Asia/Tehran', ...options }),
    );
  }
  return dateFormatterCache.get(key);
};

const toDate = (value) => {  if (value === null || value === undefined || value === '') return null;

  if (isJalaliString(value)) return jalaliToGregorian(value);

  const date = value instanceof Date ? value : new Date(value);
  return Number.isNaN(date.getTime()) ? null : date;
};

export const parseDateValue = (value) => toDate(value);

const localizeDigits = (value) =>
  currentLanguage() === 'fa' ? toPersianDigits(value) : toEnglishDigits(value);

/** ۱۴۰۵/۰۲/۰۳ */
export const formatJalali = (value) => {
  if (isJalaliString(value)) return localizeDigits(normalizeJalali(value).split(' ')[0]);

  const date = toDate(value);
  if (!date) return '—';
  return getDateFormatter({ year: 'numeric', month: '2-digit', day: '2-digit' }).format(date);
};

/** ۳ اردیبهشت ۱۴۰۵ */
export const formatJalaliLong = (value) => {
  const date = toDate(value);
  if (!date) return '—';
  return getDateFormatter({ year: 'numeric', month: 'long', day: 'numeric' }).format(date);
};

/** ۱۴۰۵/۰۲/۰۳ — ۱۴:۳۰ */
export const formatJalaliDateTime = (value) => {
  if (isJalaliString(value)) {
    const normalized = normalizeJalali(value);
    const [datePart, timePart] = normalized.split(' ');
    if (!timePart) return localizeDigits(datePart);
    return `${localizeDigits(datePart)} — ${localizeDigits(timePart)}`;
  }

  const date = toDate(value);
  if (!date) return '—';

  const day = getDateFormatter({ year: 'numeric', month: '2-digit', day: '2-digit' }).format(date);
  const time = getDateFormatter({ hour: '2-digit', minute: '2-digit', hour12: false }).format(date);

  return `${day} — ${time}`;
};

/** «۳ دقیقه پیش»، «۲ روز پیش» */
export const formatRelative = (value) => {
  const date = toDate(value);
  if (!date) return '—';

  const diffSeconds = Math.round((date.getTime() - Date.now()) / 1000);
  const absolute = Math.abs(diffSeconds);

  const formatter = new Intl.RelativeTimeFormat(currentMeta().intl, { numeric: 'auto' });

  if (absolute < 60) return formatter.format(diffSeconds, 'second');
  if (absolute < 3600) return formatter.format(Math.round(diffSeconds / 60), 'minute');
  if (absolute < 86_400) return formatter.format(Math.round(diffSeconds / 3600), 'hour');
  if (absolute < 2_592_000) return formatter.format(Math.round(diffSeconds / 86_400), 'day');

  return formatJalali(date);
};

/**
 * مقدار شمسی برای ورودی تقویم — `YYYY/MM/DD`.
 * دادهٔ API ممکن است شمسی یا ISO باشد؛ هر دو پشتیبانی می‌شوند.
 */
export const toDateInputValue = (value) => {
  if (isJalaliString(value)) return normalizeJalali(value).split(' ')[0];
  const date = toDate(value);
  if (!date) return '';
  return gregorianToJalaliString(date);
};

export const toDateTimeInputValue = (value) => {
  if (isJalaliString(value)) return normalizeJalali(value);
  const date = toDate(value);
  if (!date) return '';
  return gregorianToJalaliString(date, true);
};

/** ابتدای روز به وقت محلی، به‌شکل ISO — برای فیلترهای «از تاریخ». */
export const startOfDayIso = (value) => {
  const date = toDate(value);
  if (!date) return null;
  date.setHours(0, 0, 0, 0);
  return date.toISOString();
};
