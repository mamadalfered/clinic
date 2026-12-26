/**
 * تبدیل تاریخ شمسی/میلادی — بدون وابستگی خارجی.
 *
 * قرارداد API: تاریخ‌ها در JSON شمسی `YYYY/MM/DD` هستند (تنظیم
 * `DateDisplay:Calendar` در بک‌اند)؛ ورودی فرم‌ها هم همان قالب است و
 * تبدیل نهایی به میلادی در سرور انجام می‌شود.
 */

const JALALI_RE = /^(\d{4})[/-](\d{1,2})[/-](\d{1,2})(?:[ T](\d{1,2}):(\d{2})(?::(\d{2}))?)?$/;
const ISO_RE = /^\d{4}-\d{2}-\d{2}/;

const englishDigits = (value) =>
  String(value ?? '').replace(/[۰-۹]/g, (digit) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(digit)))
    .replace(/[٠-٩]/g, (digit) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(digit)));

export const isJalaliString = (value) => JALALI_RE.test(englishDigits(value).trim());

export const toEnglishDigits = (value) => englishDigits(value);

const formatter = new Intl.DateTimeFormat('en-US-u-ca-persian', {
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
  timeZone: 'UTC',
});

/** تاریخ میلادی → `{ jy, jm, jd }` */
export const gregorianToJalali = (date) => {
  if (!(date instanceof Date) || Number.isNaN(date.getTime())) return null;
  const parts = formatter.formatToParts(date);
  const get = (type) => Number(parts.find((part) => part.type === type)?.value);
  const jy = get('year');
  const jm = get('month');
  const jd = get('day');
  if (!jy || !jm || !jd) return null;
  return { jy, jm, jd };
};

/** `YYYY/MM/DD` شمسی → Date میلادی (UTC) */
export const jalaliToGregorian = (value) => {
  const match = englishDigits(value).trim().match(JALALI_RE);
  if (!match) return null;

  const jy = Number(match[1]);
  const jm = Number(match[2]);
  const jd = Number(match[3]);
  const hour = Number(match[4] ?? 0);
  const minute = Number(match[5] ?? 0);
  const second = Number(match[6] ?? 0);
  const approximate = Date.UTC(jy + 621, jm - 1, jd, hour, minute, second);

  // جست‌وجوی کوتاه اطراف تقریب؛ دقت تبدیل با تقویم فارسی مرورگر سنجیده می‌شود.
  for (let offset = -400; offset <= 400; offset += 1) {
    const candidate = new Date(approximate + offset * 86_400_000);
    const converted = gregorianToJalali(candidate);
    if (converted?.jy === jy && converted?.jm === jm && converted?.jd === jd) return candidate;
  }
  return null;
};

export const gregorianToJalaliString = (value, withTime = false) => {
  const date = value instanceof Date ? value : new Date(value);
  if (Number.isNaN(date.getTime())) return '';

  const parts = gregorianToJalali(date);
  if (!parts) return '';

  const pad = (number) => String(number).padStart(2, '0');
  const datePart = `${parts.jy}/${pad(parts.jm)}/${pad(parts.jd)}`;
  if (!withTime) return datePart;
  return `${datePart} ${pad(date.getUTCHours())}:${pad(date.getUTCMinutes())}`;
};

export const toPersianDigits = (value) =>
  String(value ?? '').replace(/[0-9]/g, (digit) => '۰۱۲۳۴۵۶۷۸۹'[Number(digit)]);

export const normalizeJalali = (value) => {
  const match = englishDigits(value).trim().match(JALALI_RE);
  if (!match) return '';
  const pad = (number) => String(number).padStart(2, '0');
  const datePart = `${match[1]}/${pad(match[2])}/${pad(match[3])}`;
  return match[4] !== undefined ? `${datePart} ${pad(match[4])}:${match[5]}` : datePart;
};

export const isIsoDate = (value) => ISO_RE.test(String(value ?? '').trim());
