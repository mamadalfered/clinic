import { t as translate } from '@/core/i18n';

/**
 * پیام کاتالوگ `errors` — خارج از React (پیام‌ها در زمان درخواست ساخته
 * می‌شوند، نه در رندر) از تابع `t` خارج از هوک استفاده می‌شود.
 */
const message = (key) => translate(key, { ns: 'errors' });

/**
 * خطای یکسان برنامه.
 *
 * ⚠️ چرا کلاس اختصاصی و نه Error خام: کامپوننت‌ها باید بتوانند بین
 * «شبکه قطع است» (اتصال اینترنت)، «400 اعتبارسنجی» و «403 مجوز» تفاوت
 * بگذارند و پیام مناسب نشان دهند. با Error خام مجبور می‌شدند متن پیام را
 * مقایسه کنند — که با هر تغییر متن می‌شکند.
 *
 * ⚠️ متن پیام برای نمایش است و از نام‌فضای `errors` می‌آید؛ پیام خود سرور
 * (`body.message`) اگر بیاید ترجمه نمی‌شود (محتوای API است).
 */
export class AppError extends Error {
  constructor(
    message,
    {
      code = 'UNKNOWN',
      status = 0,
      errors = null,
      correlationId = null,
      isNetwork = false,
      cause = null,
    } = {},
  ) {
    super(message, cause ? { cause } : undefined);
    this.name = 'AppError';
    this.code = code;
    this.status = status;
    this.errors = errors ?? [];
    this.correlationId = correlationId;
    this.isNetwork = isNetwork;
  }

  static fromApiResponse(body, status) {
    return new AppError(body?.message || message('request.failed'), {
      status,
      errors: body?.errors ?? [],
      correlationId: body?.correlationId ?? null,
      code: `HTTP_${status}`,
    });
  }

  static fromAxios(error) {
    if (error?.name === 'CanceledError' || error?.code === 'ERR_CANCELED') {
      return new AppError(message('request.canceled'), { code: 'CANCELED' });
    }

    if (error?.code === 'ECONNABORTED') {
      return new AppError(message('request.timeout'), {
        code: 'TIMEOUT',
        isNetwork: true,
        cause: error,
      });
    }

    const response = error?.response;

    if (!response) {
      return new AppError(message('request.network'), {
        code: 'NETWORK',
        isNetwork: true,
        cause: error,
      });
    }

    const body = response.data;

    if (body && typeof body === 'object' && 'success' in body) {
      return AppError.fromApiResponse(body, response.status);
    }

    return new AppError(message(messageKeyForStatus(response.status)), {
      status: response.status,
      code: `HTTP_${response.status}`,
      cause: error,
    });
  }
}

function messageKeyForStatus(status) {
  switch (status) {
    case 400:
      return 'status.badRequest';
    case 401:
      return 'status.unauthorized';
    case 403:
      return 'status.forbidden';
    case 404:
      return 'status.notFound';
    case 409:
      return 'status.conflict';
    case 429:
      return 'status.tooManyRequests';
    case 503:
      return 'status.unavailable';
    default:
      return status >= 500 ? 'status.server' : 'status.generic';
  }
}

export const isAppError = (error) => error instanceof AppError;

/** استخراج پیام قابل نمایش — هرگز پیام خام خطای ناشناخته به کاربر نمی‌رود. */
export const toUserMessage = (error, fallback = message('unexpected')) => {
  if (isAppError(error)) return error.message;
  return fallback;
};
