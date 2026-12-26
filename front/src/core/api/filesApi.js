import { api } from '@/core/api/http';

/**
 * API فایل‌ها.
 *
 * ⚠️ آپلود `multipart/form-data` است؛ نه این‌جا و نه در پیش‌فرض کلاینت
 * `Content-Type` را ست نکنید. با پیش‌فرض JSON، axios بدنهٔ FormData را به
 * JSON تبدیل می‌کند و فایل هرگز ارسال نمی‌شود. وقتی Content-Type ست نشود،
 * مرورگر خودش boundary را می‌سازد.
 *
 * ⚠️ دریافت فایل blob است، نه JSON؛ `unwrap` در http.js برای blob فعال
 * نمی‌شود (پاسخ غیر قراردادی دست‌نخورده برمی‌گردد).
 */
export const filesApi = {
  /**
   * آپلود فایل — خروجی: { id, url, size, contentType, ... }
   * سرور فیلد `visibility` را می‌خواند (`public`/`private`)، نه `isPublic`.
   */
  upload: (file, { onProgress, signal, visibility = 'public' } = {}) => {
    const body = new FormData();
    body.append('file', file);
    body.append('visibility', visibility);

    return api.post('/files', body, {
      signal,
      onUploadProgress: onProgress
        ? (event) => {
            if (!event.total) return;
            onProgress(Math.round((event.loaded * 100) / event.total));
          }
        : undefined,
    });
  },

  /** فرادادهٔ فایل */
  detail: (id) => api.get(`/files/${id}`),

  /** حذف فایل (مالک یا `files.manage`) */
  remove: (id) => api.delete(`/files/${id}`),

  /** دریافت محتوای فایل به‌صورت blob — برای پیش‌نمایش/دانلود */
  download: (id) => api.get(`/files/${id}`, { responseType: 'blob' }),
};

/** URL قابل استفاده در `src`/`href` برای فایل. */
export const fileUrl = (id) => (id ? `/api/files/${id}` : null);

/** نام فایل امن برای دانلود (حذف کاراکترهای مسیر). */
export const safeFileName = (name, fallback = 'file') =>
  (name || fallback).replaceAll(/[\\/:*?"<>|]/g, '-');
