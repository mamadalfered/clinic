/**
 * پیکربندی سراسری برنامه.
 *
 * ⚠️ تنها جایی که متغیرهای محیطی خوانده می‌شوند. اگر نام متغیری عوض شود،
 * فقط همین فایل تغییر می‌کند (نه ده‌ها فایل دیگر).
 */

const readEnv = (key, fallback = '') => {
  const value = import.meta.env?.[key];
  return value === undefined || value === '' ? fallback : value;
};

export const env = {
  apiUrl: readEnv('VITE_API_URL', '/api'),

  /**
   * آدرس بک‌اند فقط برای پروکسی Vite و پیام‌های خطا استفاده می‌شود.
   * ⚠️ این مقدار باید با VITE_DEV_API_TARGET در vite.config.js یکی باشد.
   */
  devApiTarget: readEnv('VITE_DEV_API_TARGET', 'http://127.0.0.1:7000'),

  appName: readEnv('VITE_APP_NAME', 'کلینیک چندتخصصی'),
  appEnv: readEnv('VITE_APP_ENV', import.meta.env?.MODE ?? 'development'),

  /**
   * لاگ درخواست‌های HTTP — پیش‌فرض false.
   * ⚠️ در تولید true نگذارید: آدرس و پارامترهای پرس‌وجو (شماره، کد ملی،
   * فیلترها) در کنسول مرورگر چاپ می‌شوند.
   */
  enableHttpLog: readEnv('VITE_ENABLE_HTTP_LOG', 'false') === 'true',
};

export const isDevelopment = env.appEnv === 'development';
export const isProduction = env.appEnv === 'production';

/**
 * کلیدهای ذخیره‌سازی — یک‌جا تعریف می‌شوند تا تایپو باعث
 * «خروج کاربر بعد از رفرش» نشود.
 */
export const STORAGE_KEYS = {
  accessToken: 'clinic.accessToken',
  refreshToken: 'clinic.refreshToken',
  authUser: 'clinic.authUser',
  theme: 'clinic.theme',
  accent: 'clinic.accent',
  language: 'clinic.language',
  languageChosen: 'clinic.languageChosen',
  phoneCountry: 'clinic.phoneCountry',
  siteConfig: 'clinic.siteConfig',

  /*
    کلیدهای دموی سایت (مرحلهٔ UI). بعد از اتصال به API حذف می‌شوند؛ فقط
    وضعیت‌های محلی‌ای هستند که پروتوتایپ هم در localStorage نگه می‌داشت.
  */
  prerollViews: 'clinic_preroll_views',
  storySeen: 'clinic_news-hub_story_seen',
  stories: 'clinic_news-hub_stories',
  hours: 'clinic_hours',
  hoursPublic: 'clinic_hours_public',
  provinces: 'clinic_provinces',
  role: 'clinic_role',
  profileCompleted: 'clinic_profile_completed',
  userMobile: 'clinic_user_mobile',
  firstName: 'clinic_first_name',
};

/** کلیدهای React Query — متمرکز تا invalidate کردن اشتباه نشود. */
export const QUERY_KEYS = {
  auth: {
    me: ['auth', 'me'],
  },
  companies: {
    all: ['companies'],
    list: (params) => ['companies', 'list', params],
    detail: (slug) => ['companies', 'detail', slug],
  },
  news: {
    all: ['news'],
    list: (params) => ['news', 'list', params],
    detail: (slug) => ['news', 'detail', slug],
  },
  ads: {
    all: ['ads'],
    list: (params) => ['ads', 'list', params],
    detail: (id) => ['ads', 'detail', id],
  },
};
