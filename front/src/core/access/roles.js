/**
 * برچسب فارسی نقش‌ها — آینهٔ `Clinic.Core.Common.Constants.Roles.Label`.
 *
 * ⚠️ نقش‌ها روی سیم همیشه snake_case هستند (`sv`، `jobseeker`…)؛ برچسب فقط
 * برای نمایش است. اگر بک‌اند نقش تازه‌ای اضافه کند، این جدول هم باید هم‌زمان
 * به‌روز شود (گارد `npm run check:permissions` واگرایی مجوزها را می‌گیرد،
 * نقش‌ها را نه — پس این فایل مرجع UI است).
 */
import { t as translate } from '@/core/i18n';
import { PERMISSIONS } from '@/core/access/permissions';

/**
 * برچسب نقش‌ها — منبع حقیقت کاتالوگ `common.roles.*` است. این Proxy فقط برای
 * سازگاری با فراخوانی‌های قدیمی `ROLE_LABELS[role]` است و در هر دسترسی،
 * ترجمهٔ زبان فعال را برمی‌گرداند (هیچ متنی در زمان بارگذاری ماژول freeze
 * نمی‌شود).
 */
export const ROLE_LABELS = new Proxy(
  {},
  {
    get: (_target, role) =>
      typeof role === 'string' && ROLE_KEYS[role] ? translate(ROLE_KEYS[role]) : undefined,
    has: (_target, role) => typeof role === 'string' && role in ROLE_KEYS,
    ownKeys: () => Object.keys(ROLE_KEYS),
    getOwnPropertyDescriptor: () => ({ enumerable: true, configurable: true }),
  },
);

/**
 * نگاشت صریح نقش → کلید کاتالوگ (`common.roles.*`).
 *
 * ⚠️ نگاشت دستی است، نه `t(\`roles.${role}\`)`؛ کلید پویا استخراج/بررسی
 * `check-i18n` را می‌شکند. نقش تازه = کلید تازه در `common.json` هر دو زبان.
 */
export const ROLE_KEYS = Object.freeze({
  admin: 'roles.admin',
  manager: 'roles.manager',
  doctor: 'roles.doctor',
  nurse: 'roles.nurse',
  receptionist: 'roles.receptionist',
  cashier: 'roles.cashier',
  accountant: 'roles.accountant',
  user: 'roles.user',
});

/**
 * برچسب نقش با بازگشت به خود کلید (نقش ناشناخته نباید خالی نمایش داده شود).
 *
 * ⚠️ `t` اختیاری است: فراخوانی تک‌آرگومانی قدیمی (`roleLabel(role)`) همان
 * برچسب فارسی `ROLE_LABELS` را می‌دهد تا صفحه‌هایی که هنوز مهاجرت نکرده‌اند
 * نشکنند.
 */
export const roleLabel = (role, t = translate) => {
  const key = ROLE_KEYS[role];
  return key ? t(key) : role;
};

/** گزینه‌های نقش برای منو/انتخاب‌گر — با `t` همان نام‌فضای `common`. */
export const roleOptions = (t) =>
  Object.keys(ROLE_LABELS).map((value) => ({ value, label: roleLabel(value, t) }));

/**
 * نقش‌هایی که مدیر می‌تواند تخصیص دهد — برچسب به‌صورت getter خوانده می‌شود تا
 * با تغییر زبان، بدون بازسازی آرایه به‌روز شود.
 */
export const ASSIGNABLE_ROLES = Object.freeze(
  Object.keys(ROLE_KEYS).map((value) => ({
    value,
    get label() {
      return roleLabel(value);
    },
  })),
);

/** مقصد پرسنل (پنل کلینیک) و بیمار («نوبت‌های من»). */
export const STAFF_HOME = '/clinic/appointments';
export const PATIENT_HOME = '/me';
export const DOCTOR_HOME = '/doctor';

/**
 * خانهٔ هر نقش بعد از ورود — پنل اختصاصی خودش.
 */
export const ROLE_HOMES = Object.freeze({
  admin: STAFF_HOME,
  manager: STAFF_HOME,
  doctor: DOCTOR_HOME,
});

/**
 * مقصد بعد از ورود — نقش‌آگاه.
 *
 * ⚠️ قبلاً برای همه `STAFF_HOME` بود، پس بیمار (نقش `user` بدون `care.read`)
 * به پنل پرسنل می‌رفت و گارد او را به `/forbidden` می‌انداخت. حالا:
 *  - نقش `doctor` → پنل پزشک (`/doctor`)
 *  - مجوز پرسنلی (`care.read`) → پنل منشی
 *  - در غیر این صورت → «نوبت‌های من» (`/me`)
 *
 * @param {(permission: string) => boolean} [hasPermission] تابع سنجش مجوز
 *   (مثلاً `authActions.hasPermission`)؛ بدون آن، پیش‌فرض بیمار در نظر گرفته
 *   می‌شود تا هیچ‌کس به‌اشتباه وارد پنل پرسنل نشود.
 * @param {(role: string) => boolean} [hasRole] تابع سنجش نقش (مثلاً
 *   `authActions.hasRole`) برای هدایت پزشک به پنل خودش.
 */
export const homeForRoles = (hasPermission, hasRole) => {
  if (hasRole?.('doctor')) return DOCTOR_HOME;
  return hasPermission?.(PERMISSIONS.CARE_READ) ? STAFF_HOME : PATIENT_HOME;
};
