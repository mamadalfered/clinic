import { STORAGE_KEYS } from '@/config/env';

/**
 * لایهٔ ذخیره‌سازی محلی.
 *
 * ⚠️ تنها جایی که localStorage صدا زده می‌شود. دلیل:
 *   ۱) در حالت private/مسدود، localStorage استثنا می‌دهد و کل برنامه سفید
 *      می‌شود؛ این‌جا خطا بلعیده می‌شود.
 *   ۲) کلیدها یک‌جا تعریف شده‌اند.
 */

const memoryFallback = new Map();

const safeGet = (key) => {
  try {
    return window.localStorage.getItem(key);
  } catch {
    return memoryFallback.get(key) ?? null;
  }
};

const safeSet = (key, value) => {
  try {
    window.localStorage.setItem(key, value);
  } catch {
    memoryFallback.set(key, value);
  }
};

const safeRemove = (key) => {
  try {
    window.localStorage.removeItem(key);
  } catch {
    memoryFallback.delete(key);
  }
};

export const storage = {
  get: safeGet,
  set: safeSet,
  remove: safeRemove,

  getJson(key) {
    const raw = safeGet(key);
    if (!raw) return null;

    try {
      return JSON.parse(raw);
    } catch {
      // دادهٔ خراب نباید برنامه را بشکند
      safeRemove(key);
      return null;
    }
  },

  setJson(key, value) {
    try {
      safeSet(key, JSON.stringify(value));
    } catch {
      // چرخهٔ مرجع یا سهمیهٔ پر — بی‌صدا رد شود
    }
  },
};

/**
 * توکن‌ها — API جدا تا هیچ کامپوننتی مستقیم به کلید دست نزند.
 *
 * ⚠️ Refresh Token در localStorage است (نه sessionStorage) تا «مرا به خاطر
 * بسپار» کار کند. اگر سیاست امنیتی سخت‌گیرانه‌تری داری، آن را به کوکی
 * HttpOnly منتقل کن (مستند front/docs/SECURITY.md).
 */
export const tokenStorage = {
  getAccess: () => safeGet(STORAGE_KEYS.accessToken),
  getRefresh: () => safeGet(STORAGE_KEYS.refreshToken),

  set({ accessToken, refreshToken }) {
    if (accessToken) safeSet(STORAGE_KEYS.accessToken, accessToken);
    if (refreshToken) safeSet(STORAGE_KEYS.refreshToken, refreshToken);
  },

  clear() {
    safeRemove(STORAGE_KEYS.accessToken);
    safeRemove(STORAGE_KEYS.refreshToken);
  },
};

export const userStorage = {
  get: () => storage.getJson(STORAGE_KEYS.authUser),
  set: (user) => storage.setJson(STORAGE_KEYS.authUser, user),
  clear: () => storage.remove(STORAGE_KEYS.authUser),
};
