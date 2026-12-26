/**
 * شمارهٔ موبایلی که کد تأیید برایش ارسال شده — بین دو مرحلهٔ ورود.
 *
 * ⚠️ در `sessionStorage` نگه داشته می‌شود تا رفرش صفحه مرحلهٔ OTP را از دست
 * ندهد؛ مقدار حساس نیست (فقط شمارهٔ خود کاربر) و پس از ورود پاک می‌شود.
 */
const STORAGE_KEY = 'clinic.auth.otp.pending';

export const pendingOtp = {
  get: () => {
    try {
      return globalThis.sessionStorage?.getItem(STORAGE_KEY) ?? '';
    } catch {
      return '';
    }
  },
  set: (mobile) => {
    try {
      globalThis.sessionStorage?.setItem(STORAGE_KEY, mobile);
    } catch {
      /* حالت خصوصی مرورگر — بی‌صدا رد می‌شویم. */
    }
  },
  clear: () => {
    try {
      globalThis.sessionStorage?.removeItem(STORAGE_KEY);
    } catch {
      /* بی‌صدا */
    }
  },
};