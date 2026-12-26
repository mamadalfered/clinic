import { isAppError, toUserMessage } from '@/core/errors/AppError';
import { toast } from '@/core/ui/toast.store';
import { t } from '@/core/i18n';
import { isDevelopment } from '@/config/env';

/** پیام پیش‌فرض کاتالوگ `errors` — خارج از React، پس از `t` خارج از هوک. */
const unexpectedMessage = () => t('unexpected', { ns: 'errors' });

/**
 * مدیریت خطای UI — یک‌جا، تا هر صفحه پیام متفاوتی نسازد.
 *
 * ⚠️ در توسعه، خطای کامل در کنسول چاپ می‌شود؛ در تولید فقط پیام کاربر.
 * چاپ جزئیات خطا در تولید می‌تواند مسیر فایل و ساختار داخلی را لو بدهد.
 */
export const notifyError = (error, fallback = unexpectedMessage()) => {
  const message = toUserMessage(error, fallback);

  if (isDevelopment) console.error('[api error]', error);

  toast.error(message);
  return message;
};

/**
 * خطاهای اعتبارسنجی سرور به‌صورت فهرست می‌آیند (نه نگاشت فیلد).
 * این تابع فهرست را برمی‌گرداند تا فرم بتواند بالای خود نشان دهد.
 */
export const getValidationErrors = (error) => {
  if (!isAppError(error)) return [];
  return error.errors ?? [];
};

/** پیام کوتاه برای نمایش درون‌خطی (مثلاً زیر فیلد). */
export const getInlineError = (error) => {
  if (!error) return null;
  return toUserMessage(error);
};

/**
 * «تلاش دوباره» برای Query — خطاهایی که با تلاش دوباره درست می‌شوند.
 */
export const isRetryable = (error) =>
  isAppError(error) ? error.isNetwork || error.status >= 500 : false;
