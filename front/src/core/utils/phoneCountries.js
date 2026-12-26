import { digitsOnly } from '@/core/utils/mobile';

/**
 * دادهٔ مرجع کشورها برای انتخاب پیش‌شمارهٔ موبایل.
 *
 * ⚠️ این فایل «دادهٔ مرجعِ UI» است (مثل roles.js)، نه محتوای کاربر؛ در لایهٔ
 * core نگه‌داری می‌شود تا گارد دادهٔ درون‌خطیِ features آن را نبیند. نام کشور
 * از `Intl.DisplayNames` زبان فعال می‌آید (بدون نگهداری ۵۰۰ کلید ترجمه) و
 * پرچم از emoji منطقه‌ای ساخته می‌شود؛ فقط کد پیش‌شماره ثابت است.
 *
 * ⚠️ اعتبارسنجی این‌جا فقط برای تجربهٔ کاربر است؛ سرور شکل E.164 را مستقل
 * بررسی می‌کند (MobileNumbers). ایران قاعدهٔ دقیق ۰۹xxxxxxxxx دارد.
 */

export const DEFAULT_COUNTRY = 'IR';

/** ISO 3166-1 alpha-2 → کد پیش‌شماره (بدون +). */
export const COUNTRY_DIAL_CODES = Object.freeze({
  AF: '93', AL: '355', DZ: '213', AS: '1684', AD: '376', AO: '244', AI: '1264',
  AG: '1268', AR: '54', AM: '374', AW: '297', AU: '61', AT: '43', AZ: '994',
  BS: '1242', BH: '973', BD: '880', BB: '1246', BY: '375', BE: '32', BZ: '501',
  BJ: '229', BM: '1441', BT: '975', BO: '591', BA: '387', BW: '267', BR: '55',
  BN: '673', BG: '359', BF: '226', BI: '257', KH: '855', CM: '237', CA: '1',
  CV: '238', KY: '1345', CF: '236', TD: '235', CL: '56', CN: '86', CO: '57',
  KM: '269', CG: '242', CD: '243', CR: '506', CI: '225', HR: '385', CU: '53',
  CY: '357', CZ: '420', DK: '45', DJ: '253', DM: '1767', DO: '1809', EC: '593',
  EG: '20', SV: '503', GQ: '240', ER: '291', EE: '372', ET: '251', FJ: '679',
  FI: '358', FR: '33', GA: '241', GM: '220', GE: '995', DE: '49', GH: '233',
  GR: '30', GD: '1473', GU: '1671', GT: '502', GN: '224', GW: '245', GY: '592',
  HT: '509', HN: '504', HK: '852', HU: '36', IS: '354', IN: '91', ID: '62',
  IR: '98', IQ: '964', IE: '353', IL: '972', IT: '39', JM: '1876', JP: '81',
  JO: '962', KZ: '7', KE: '254', KI: '686', KW: '965', KG: '996', LA: '856',
  LV: '371', LB: '961', LS: '266', LR: '231', LY: '218', LI: '423', LT: '370',
  LU: '352', MO: '853', MK: '389', MG: '261', MW: '265', MY: '60', MV: '960',
  ML: '223', MT: '356', MH: '692', MR: '222', MU: '230', MX: '52', FM: '691',
  MD: '373', MC: '377', MN: '976', ME: '382', MA: '212', MZ: '258', MM: '95',
  NA: '264', NR: '674', NP: '977', NL: '31', NZ: '64', NI: '505', NE: '227',
  NG: '234', KP: '850', NO: '47', OM: '968', PK: '92', PW: '680', PS: '970',
  PA: '507', PG: '675', PY: '595', PE: '51', PH: '63', PL: '48', PT: '351',
  PR: '1787', QA: '974', RE: '262', RO: '40', RU: '7', RW: '250', KN: '1869',
  LC: '1758', VC: '1784', WS: '685', SM: '378', ST: '239', SA: '966', SN: '221',
  RS: '381', SC: '248', SL: '232', SG: '65', SK: '421', SI: '386', SB: '677',
  SO: '252', ZA: '27', KR: '82', SS: '211', ES: '34', LK: '94', SD: '249',
  SR: '597', SZ: '268', SE: '46', CH: '41', SY: '963', TW: '886', TJ: '992',
  TZ: '255', TH: '66', TL: '670', TG: '228', TO: '676', TT: '1868', TN: '216',
  TR: '90', TM: '993', TC: '1649', TV: '688', UG: '256', UA: '380', AE: '971',
  GB: '44', US: '1', UY: '598', UZ: '998', VU: '678', VE: '58', VN: '84',
  YE: '967', ZM: '260', ZW: '263',
});

/** کشورهای هم‌کد (مثل +1) کدام ISO پیش‌فرض بگیرند. */
const PREFERRED_ISO_BY_DIAL = Object.freeze({
  '1': 'US', '7': 'RU', '44': 'GB', '61': 'AU', '262': 'RE', '590': 'GP',
});

export const COUNTRY_ISOS = Object.freeze(Object.keys(COUNTRY_DIAL_CODES));

export const isKnownCountry = (iso) => Boolean(iso && COUNTRY_DIAL_CODES[iso]);

export const dialCode = (iso) => COUNTRY_DIAL_CODES[iso] ?? '';

/** اولین/ترجیحی ISO برای یک پیش‌شماره (برای parse کردن E.164). */
export const isoFromDial = (dial) => {
  const code = String(dial ?? '').replace(/^\+/, '');
  if (PREFERRED_ISO_BY_DIAL[code]) return PREFERRED_ISO_BY_DIAL[code];
  return COUNTRY_ISOS.find((iso) => COUNTRY_DIAL_CODES[iso] === code) ?? null;
};

/** پرچم emoji از کد ISO (regional indicator). */
export const countryFlag = (iso) =>
  String(iso ?? '').toUpperCase().replace(/[A-Z]/g, (c) => String.fromCodePoint(127397 + c.charCodeAt(0)));

/** نام کشور به زبان فعال — از Intl.DisplayNames (بدون کلید ترجمهٔ دستی). */
const displayNamesCache = new Map();

const regionNames = (lang) => {
  if (!displayNamesCache.has(lang)) {
    try {
      displayNamesCache.set(lang, new Intl.DisplayNames([lang], { type: 'region' }));
    } catch {
      displayNamesCache.set(lang, null);
    }
  }
  return displayNamesCache.get(lang);
};

export const countryName = (iso, lang = 'fa') => {
  if (!iso) return '';
  try {
    return regionNames(lang)?.of(iso) ?? iso;
  } catch {
    return iso;
  }
};

/** طول مجاز شمارهٔ ملی (بدون صفر trunk) برای کشورهای پرکاربرد. */
const NATIONAL_LENGTH = Object.freeze({
  IR: [10, 10], US: [10, 10], CA: [10, 10], GB: [10, 10], DE: [9, 11],
  FR: [9, 9], IT: [9, 10], ES: [9, 9], NL: [9, 9], SE: [9, 9], NO: [8, 8],
  DK: [8, 8], FI: [9, 10], PL: [9, 9], PT: [9, 9], GR: [10, 10], BE: [9, 9],
  AT: [10, 11], CH: [9, 9], IE: [9, 9], RU: [10, 10], UA: [9, 9], TR: [10, 10],
  AE: [9, 9], SA: [9, 9], QA: [8, 8], KW: [8, 8], BH: [8, 8], OM: [8, 8],
  IQ: [10, 10], PK: [10, 10], IN: [10, 10], BD: [10, 10], CN: [11, 11],
  JP: [10, 10], KR: [10, 11], ID: [9, 12], MY: [9, 10], SG: [8, 8], TH: [9, 9],
  VN: [9, 10], PH: [10, 10], AU: [9, 9], NZ: [8, 10], BR: [10, 11], MX: [10, 10],
  AR: [10, 10], EG: [10, 10], ZA: [9, 9], NG: [10, 10], KE: [9, 9],
});

/** شمارهٔ ملیِ تمیز (فارسی/عربی→لاتین، حذف صفر trunk ایران). */
export const nationalNumber = (iso, value) => {
  let digits = digitsOnly(value);
  if (iso === 'IR' && digits.startsWith('0')) digits = digits.slice(1);
  return digits;
};

/** ساخت E.164 از کشور + شمارهٔ ملی (خروجی خالی اگر ناقص). */
export const buildE164 = (iso, value) => {
  const digits = nationalNumber(iso, value);
  const code = dialCode(iso);
  return digits && code ? `+${code}${digits}` : '';
};

/** اعتبارسنجی سمت کاربر: ایران دقیق، بقیه طول عمومیِ معقول. */
export const isValidPhone = (iso, value) => {
  const digits = nationalNumber(iso, value);
  if (!digits || !isKnownCountry(iso)) return false;
  if (iso === 'IR') return /^9\d{9}$/.test(digits);
  const [min, max] = NATIONAL_LENGTH[iso] ?? [5, 13];
  return digits.length >= min && digits.length <= max;
};

/** تجزیهٔ E.164 به { iso, national } برای مقدار اولیهٔ ورودی. */
export const parseE164 = (value) => {
  const raw = String(value ?? '').trim();
  if (!raw.startsWith('+')) {
    // مقدار ملیِ قدیمی (09xxxxxxxxx) → ایران.
    const digits = digitsOnly(raw);
    if (/^0?9\d{9}$/.test(digits)) return { iso: 'IR', national: nationalNumber('IR', digits) };
    return null;
  }

  const digits = digitsOnly(raw);
  // بلندترین کد کشورِ منطبق (۱ تا ۳ رقم).
  for (let len = 3; len >= 1; len -= 1) {
    const code = digits.slice(0, len);
    const iso = isoFromDial(code);
    if (iso && dialCode(iso) === code) {
      return { iso, national: digits.slice(len) };
    }
  }

  return null;
};

/** اعتبارسنجی رشتهٔ E.164 (یا مقدار ملیِ قدیمی ایران) برای اسکیماهای فرم. */
export const isValidE164 = (value) => {
  const parsed = parseE164(value);
  return parsed !== null && isValidPhone(parsed.iso, parsed.national);
};

/** نمونهٔ شمارهٔ ملی برای placeholder (بدون صفر trunk، ارقام لاتین). */
const NATIONAL_EXAMPLES = Object.freeze({
  IR: '912 345 6789', US: '202 555 1234', CA: '202 555 1234', GB: '7911 123456',
  DE: '1512 3456789', FR: '6 12 34 56 78', AE: '50 123 4567', TR: '532 123 4567',
});

export const exampleNational = (iso) => NATIONAL_EXAMPLES[iso] ?? '';

/** حدس کشور از زبان مرورگر (fa-IR→IR، en-US→US). */
export const guessFromLocale = () => {
  if (typeof navigator === 'undefined' || !navigator.language) return null;
  try {
    const region = new Intl.Locale(navigator.language).maximize().region;
    return isKnownCountry(region) ? region : null;
  } catch {
    return null;
  }
};