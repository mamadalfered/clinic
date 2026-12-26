import { api, publicApi } from '@/core/api/http';


/**
 * سرویس احراز هویت — تنها مسیر تماس با /api/auth.
 *
 * ⚠️ بازگشت همهٔ متدها «data خالص» است (پوشش ApiResponse در http.js باز
 * می‌شود). کامپوننت هرگز axios یا ساختار پاسخ را نمی‌شناسد.
 */
export const authApi = {
  /** ورود با رمز — خروجی: { accessToken, refreshToken, user } */
  login: (payload) => publicApi.post('/auth/login', payload),

  /** خروج — توکن جاری یا همهٔ نشست‌ها */
  logout: (payload) => api.post('/auth/logout', payload),

  /** کاربر جاری با نقش‌ها و مجوزها */
  me: () => api.get('/auth/me'),

  /** درخواست کد یکبارمصرف — خروجی: { mobile, expiresInSeconds, devCode? } */
  requestOtp: (payload) => publicApi.post('/auth/otp/request', payload),

  /** تأیید کد — خروجی: { accessToken, refreshToken, user } */
  verifyOtp: (payload) => publicApi.post('/auth/otp/verify', payload),

  /** کاتالوگ نقش‌های قابل انتخاب در تکمیل پروفایل */
  roles: () => publicApi.get('/auth/roles'),

  /**
   * پنل تست OTP — فقط با کلید تست سرور.
   * ⚠️ این متد در جریان عادی ورود استفاده نمی‌شود.
   */
  testOtpDirectory: (key) =>
    publicApi.get('/auth/test-otp-directory', { headers: { 'X-Otp-Test-Key': key } }),

  /** تکمیل پروفایل — نقش + نام نمایشی؛ توکن تازه برمی‌گردد */
  completeProfile: (payload) => api.post('/auth/complete-profile', payload),

  /** تمدید نشست */
  refresh: (refreshToken) => publicApi.post('/auth/refresh', { refreshToken }),

  /** تغییر فیلد حساس (موبایل/ایمیل) — صف تأیید */
  requestSensitiveChange: (payload) => api.post('/users/me/sensitive-changes', payload),
};

/**
 * نگهداری شمارهٔ موبایلِ در حال تأیید.
 *
 * ⚠️ چرا ذخیره می‌شود: اگر کاربر بین دو مرحله صفحه را رفرش کند، باید همان
 * شماره را ببیند؛ نگه‌داشتن در state ماژول با رفرش پاک می‌شود.
 * ⚠️ هیچ کد/توکنی این‌جا ذخیره نمی‌شود.
 */
