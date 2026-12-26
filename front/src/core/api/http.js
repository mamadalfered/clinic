import axios from 'axios';
import { env, isDevelopment } from '@/config/env';
import { tokenStorage } from '@/core/storage';
import { AppError } from '@/core/errors/AppError';
import i18n, { t } from '@/core/i18n';

/** پیام نمایشی از کاتالوگ `errors` — بیرون از React، پس `t` خارج از هوک. */
const message = (key) => t(key, { ns: 'errors' });

/* ==========================================================================
   کلاینت HTTP مرکزی
   --------------------------------------------------------------------------
   قواعد این فایل (نقض نکنید):
     ۱) هیچ کامپوننتی مستقیماً axios صدا نمی‌زند — همه از services هر فیچر.
     ۲) هر service پاسخ «باز شده» برمی‌گرداند (data خالص)، نه پوشش axios.
     ۳) خطاها این‌جا به AppError تبدیل می‌شوند.
     ۴) تمدید توکن فقط یک‌بار هم‌زمان اجرا می‌شود (single-flight).
   ========================================================================== */

/** کدهایی که هرگز نباید تمدید توکن را تحریک کنند. */
const NO_REFRESH_CODES = new Set(['AUTH_INVALID_CREDENTIALS', 'AUTH_ACCOUNT_LOCKED']);

/** مسیرهایی که خودشان نباید در چرخهٔ تمدید شرکت کنند. */
const AUTH_ENDPOINTS = ['/auth/refresh', '/auth/login'];

const isAuthEndpoint = (url = '') => AUTH_ENDPOINTS.some((endpoint) => url.includes(endpoint));

const createClient = () => {
  /*
   * ⚠️ `Content-Type` پیش‌فرض را ست نکنید. axios برای بدنهٔ شیء خودش
   * `application/json` می‌گذارد؛ اما اگر پیش‌فرض JSON باشد، آپلود
   * `FormData` را به JSON تبدیل می‌کند (`formDataToJSON`) و فایل از دست
   * می‌رود — سرور «فایلی برای آپلود ارسال نشده است» می‌دهد.
   */
  const client = axios.create({
    baseURL: env.apiUrl,
    timeout: 30_000,
    headers: { Accept: 'application/json' },
  });

  return client;
};

/** کلاینت احراز‌شده — هدر Authorization به آن اضافه می‌شود. */
export const api = createClient();

/** کلاینت عمومی — برای ورود و مسیرهای بدون نیاز به نشست. */
export const publicApi = createClient();

const createRequestId = () =>
  globalThis.crypto?.randomUUID?.().replaceAll('-', '') ??
  `${Date.now().toString(36)}${Math.random().toString(36).slice(2, 10)}`;

/**
 * زبان فعال را با هر درخواست می‌فرستد تا پیام‌های سرور (خطا، ۴۰۱/۴۰۳،
 * Rate Limit) هم‌زبان رابط برگردند. هدر در هر درخواست تازه محاسبه می‌شود،
 * چون کاربر می‌تواند زبان را بدون ریلود عوض کند.
 */
const attachLanguage = (config) => {
  config.headers['Accept-Language'] = i18n.language ?? 'fa';
  return config;
};

api.interceptors.request.use((config) => {
  attachLanguage(config);

  const token = tokenStorage.getAccess();
  if (token) config.headers.Authorization = `Bearer ${token}`;

  config.headers['X-Request-Id'] = config.headers['X-Request-Id'] ?? createRequestId();

  if (env.enableHttpLog && isDevelopment) logRequest(config);
  return config;
});

publicApi.interceptors.request.use(attachLanguage);

/**
 * باز کردن پوشش ApiResponse.
 * خروجی: data خالص، یا null برای پاسخ‌های بدون بدنه.
 */
const unwrap = (response) => {
  const body = response?.data;

  if (body === undefined || body === null) return null;
  if (typeof body !== 'object') return body;

  if ('success' in body) {
    if (body.success === false) throw AppError.fromApiResponse(body, response.status);
    return body.data === undefined ? null : body.data;
  }

  // پاسخ غیر قراردادی (مثلاً فایل) دست‌نخورده برمی‌گردد
  return body;
};

/* --------------------------------------------------------------------------
   تمدید نشست — Single Flight
   --------------------------------------------------------------------------
   اگر ده درخواست هم‌زمان ۴۰۱ بگیرند، نباید ده بار refresh بزنیم؛ همهٔ آن‌ها
   روی یک Promise منتظر می‌مانند و یک Refresh Token مصرف می‌شود.
   -------------------------------------------------------------------------- */

let refreshPromise = null;
let proactiveTimer = null;

/** زمان انقضای JWT (ثانیه) — برای زمان‌بندی تمدید بی‌صدا. */
const accessTokenExpiry = (token) => {
  try {
    const payload = String(token ?? '').split('.')[1];
    if (!payload) return 0;
    const normalized = payload.replaceAll('-', '+').replaceAll('_', '/');
    const padded = normalized.padEnd(Math.ceil(normalized.length / 4) * 4, '=');
    const parsed = JSON.parse(globalThis.atob(padded));
    return Number(parsed?.exp ?? 0) * 1000;
  } catch {
    return 0;
  }
};

/**
 * تمدید را کمی قبل از انقضا انجام می‌دهد تا کاربر هرگز ۴۰۱ نبیند.
 * اگر زمان گذشته باشد، فوراً تمدید می‌کند.
 */
export const scheduleProactiveRefresh = (expiresAt) => {
  if (proactiveTimer) {
    globalThis.clearTimeout(proactiveTimer);
    proactiveTimer = null;
  }

  if (!tokenStorage.getRefresh()) return;

  const expiry = Number(expiresAt) || accessTokenExpiry(tokenStorage.getAccess());
  if (!expiry) return;

  const delay = Math.max(0, expiry - Date.now() - 120_000);
  proactiveTimer = globalThis.setTimeout(() => {
    proactiveTimer = null;
    refreshSession().catch((error) => {
      const authFailure = error?.status === 401 || String(error?.code ?? '').startsWith('AUTH_');
      if (authFailure) {
        tokenStorage.clear();
        globalThis.window?.dispatchEvent(new Event('auth:expired'));
        return;
      }
      /* خطای شبکه/سرور نباید نشست معتبر را پاک کند؛ کمی بعد دوباره تلاش می‌کنیم. */
      proactiveTimer = globalThis.setTimeout(() => scheduleFromStoredToken(), 60_000);
    });
  }, delay);
};

export const scheduleFromStoredToken = () => {
  const expiry = accessTokenExpiry(tokenStorage.getAccess());
  if (expiry) scheduleProactiveRefresh(expiry);
};

export const clearProactiveRefresh = () => {
  if (proactiveTimer) {
    globalThis.clearTimeout(proactiveTimer);
    proactiveTimer = null;
  }
};

const refreshSession = () => {
  if (refreshPromise) return refreshPromise;

  refreshPromise = (async () => {
    const refreshToken = tokenStorage.getRefresh();

    if (!refreshToken) {
      throw new AppError(message('request.noSession'), { code: 'AUTH_NO_REFRESH', status: 401 });
    }

    const response = await publicApi.post('/auth/refresh', { refreshToken });
    /* `publicApi` پاسخ ApiResponse را باز می‌کند؛ بنابراین پاسخ معمولاً خود
       AuthResponse است، نه پوشش `{ success, data }`. هر دو شکل را می‌پذیریم. */
    const session = response?.accessToken
      ? response
      : (response?.data?.accessToken ? response.data : null);

    if (!session?.accessToken) {
      throw new AppError(message('request.refreshFailed'), {
        code: 'AUTH_REFRESH_FAILED',
        status: 401,
      });
    }

    tokenStorage.set({
      accessToken: session.accessToken,
      refreshToken: session.refreshToken,
    });

    scheduleProactiveRefresh(session.accessTokenExpiresAt);

    window.dispatchEvent(new CustomEvent('auth:refreshed', { detail: session.user }));

    return session.accessToken;
  })().finally(() => {
    refreshPromise = null;
  });

  return refreshPromise;
};

const handleResponseError = async (error) => {
  const original = error.config;
  const status = error.response?.status;
  const appError = AppError.fromAxios(error);

  const canRetry =
    status === 401 &&
    original &&
    !original._retry &&
    !isAuthEndpoint(original.url) &&
    !NO_REFRESH_CODES.has(appError.code);

  if (canRetry) {
    original._retry = true;

    try {
      const accessToken = await refreshSession();
      original.headers = original.headers ?? {};
      original.headers.Authorization = `Bearer ${accessToken}`;
      return api(original);
    } catch {
      tokenStorage.clear();
      window.dispatchEvent(new Event('auth:expired'));
      throw new AppError(message('request.expired'), {
        code: 'AUTH_EXPIRED',
        status: 401,
      });
    }
  }

  if (env.enableHttpLog && isDevelopment) logError(error);
  throw appError;
};

api.interceptors.response.use((response) => {
  scheduleProactiveRefresh(response?.data?.data?.accessTokenExpiresAt);
  if (env.enableHttpLog && isDevelopment) logResponse(response);
  return unwrap(response);
}, handleResponseError);

publicApi.interceptors.response.use((response) => {
  scheduleProactiveRefresh(response?.data?.data?.accessTokenExpiresAt);
  if (env.enableHttpLog && isDevelopment) logResponse(response);
  return unwrap(response);
}, async (error) => {
  throw AppError.fromAxios(error);
});

/* --------------------------------------------------------------------------
   لاگ توسعه — فقط متد، مسیر و زمان؛ هرگز بدنه (ممکن است رمز داشته باشد).
   -------------------------------------------------------------------------- */

const logRequest = (config) => {
  console.warn(`[http] → ${config.method?.toUpperCase()} ${config.url}`, {
    params: config.params,
  });
};

const logResponse = (response) => {
  console.warn(
    `[http] ← ${response.status} ${response.config?.method?.toUpperCase()} ${response.config?.url}`,
  );
};

const logError = (error) => {
  console.warn('[http] ✕', error?.config?.method?.toUpperCase(), error?.config?.url, error?.message);
};

/* --------------------------------------------------------------------------
   دانلود فایل
   --------------------------------------------------------------------------
   ⚠️ برای فایل، پاسخ دیگر JSON نیست و unwrap آن را دست‌نخورده برمی‌گرداند.
   -------------------------------------------------------------------------- */

export const downloadApiFile = async (
  url,
  { params, fileName, fallbackName = 'download', timeout = 120_000 } = {},
) => {
  const blob = await api.get(url, { params, responseType: 'blob', timeout });
  return saveBlobAsFile(blob, fileName || fallbackName);
};

export function saveBlobAsFile(blob, fileName) {
  if (!(blob instanceof Blob)) return false;

  const objectUrl = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = objectUrl;
  anchor.download = fileName;
  document.body.appendChild(anchor);
  anchor.click();
  anchor.remove();

  // آزادسازی حافظه پس از شروع دانلود
  setTimeout(() => URL.revokeObjectURL(objectUrl), 1500);
  return true;
}

export default api;
