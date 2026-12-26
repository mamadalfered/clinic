import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import { STORAGE_KEYS } from '@/config/env';
import { storage } from '@/core/storage';
import {
  DEFAULT_LANGUAGE,
  FALLBACK_LANGUAGE,
  LANGUAGES,
  getLanguageMeta,
  isSupportedLanguage,
} from './languages';
import { readSiteConfigCache } from './siteConfigCache';

/**
 * راه‌اندازی i18next — هر فایل نام‌فضا از `import.meta.glob` یک chunk جدا
 * است و فقط با اولین استفاده دانلود می‌شود.
 *
 * ⚠️ پیش از اولین رندر فقط `BOOT_NAMESPACES` لازم است (پوسته، toast و
 * پیام‌های خطای مشترک). بقیهٔ نام‌فضاها را بک‌اند همین فایل هنگام اولین
 * `useTranslation` همان صفحه می‌آورد؛ پس بارگذاری اولیه به ۲۶ فایل × هر
 * زبان وابسته نیست.
 * ⚠️ زبان از دو منبع به‌ترتیب اولویت انتخاب می‌شود: `?lang=` در URL و
 * `localStorage`؛ در نبود هر دو، **فارسی** (زبان پیش‌فرض) انتخاب می‌شود.
 * تشخیص خودکار زبان مرورگر عمداً غیرفعال است تا سایت برای همهٔ کاربران
 * تازه با فارسی باز شود. برای تست سریع: `/404?lang=en` و برگشت با
 * `?lang=fa`. `lang`/`dir` همیشه روی `<html>` ست می‌شود (نه روی body).
 */

export const DEFAULT_NAMESPACE = 'common';

/**
 * نام‌فضاهایی که در پوستهٔ همهٔ صفحات (و پیام‌های خارج از React مثل toast و
 * خطای HTTP) استفاده می‌شوند و باید پیش از رندر آماده باشند.
 * ⚠️ نام‌فضای تازه فقط وقتی به این فهرست اضافه شود که واقعاً پیش از رندر
 * لازم است؛ وگرنه بارگذاری اولیه سنگین می‌شود.
 */
export const BOOT_NAMESPACES = Object.freeze(['shell', 'common', 'errors']);

const loaders = import.meta.glob('./locales/*/*.json');
const pending = new Map();

const loadNamespace = (language, namespace) => {
  const file = `./locales/${language}/${namespace}.json`;
  const loader = loaders[file];

  if (!loader) return Promise.resolve({});

  if (!pending.has(file)) {
    pending.set(
      file,
      loader().then((module) => module.default ?? module),
    );
  }

  return pending.get(file);
};

/*
  بک‌اند i18next روی همان glob — درخواست شبکه‌ای ندارد؛ Vite هر فایل JSON را
  chunk جدا می‌سازد و همین‌جا با dynamic import واکشی می‌شود.
  `partialBundledLanguages` لازم است تا منابعی که پیش از رندر داده‌ایم فوراً
  «بارگذاری‌شده» حساب شوند و بقیه از این بک‌اند بیایند.
*/
const globBackend = {
  type: 'backend',
  init() {},
  read(language, namespace, callback) {
    loadNamespace(language, namespace)
      .then((data) => callback(null, data))
      .catch((error) => callback(error, false));
  },
};

const normalize = (value) => String(value ?? '').split('-')[0].toLowerCase();

const isReady = (code) => isSupportedLanguage(code) && LANGUAGES[code].status === 'ready';

const readLanguageFromUrl = () => {
  if (typeof window === 'undefined') return null;
  const code = normalize(new URLSearchParams(window.location.search).get('lang'));
  return isSupportedLanguage(code) ? code : null;
};

const resolveInitialLanguage = () => {
  const stored = normalize(storage.get(STORAGE_KEYS.language));

  /*
    اولویت: `?lang=` → انتخاب قبلی کاربر → زبان پیش‌فرض (فارسی) → اولین زبان
    فعال. تشخیص زبان مرورگر عمداً حذف شده است تا سایت برای کاربر تازه همیشه
    فارسی باز شود؛ کاربر می‌تواند از سوییچ هدر زبان را عوض کند و انتخابش در
    localStorage می‌ماند. «زبان فعال» از آخرین پیکربندی سایت (کش محلی) می‌آید؛
    اگر ادمین فقط یک زبان را مجاز کرده باشد، همان انتخاب می‌شود.
  */
  const enabled = readSiteConfigCache()?.languages.filter(isReady) ?? null;
  const allowed = (code) => (enabled ? enabled.includes(code) : true);

  const picked = [
    readLanguageFromUrl(),
    isReady(stored) ? stored : null,
    allowed(DEFAULT_LANGUAGE) ? DEFAULT_LANGUAGE : null,
  ].find((code) => code && allowed(code));

  return picked ?? enabled?.[0] ?? DEFAULT_LANGUAGE;
};

/**
 * آیا کاربر (یا URL) زبان را صریحاً انتخاب کرده است؟
 * `LanguageGate` فقط وقتی زبان را به پیش‌فرض ادمین تغییر می‌دهد که کاربر
 * انتخابی نداشته باشد؛ مقدار `clinic.language` که init خودش می‌نویسد
 * «انتخاب کاربر» حساب نمی‌شود.
 */
export const hasLanguagePreference = () => {
  if (typeof window === 'undefined') return false;
  if (readLanguageFromUrl()) return true;
  return storage.get(STORAGE_KEYS.languageChosen) === '1';
};

const applyLanguage = (language) => {
  const meta = getLanguageMeta(language);
  const root = document.documentElement;

  root.lang = language;
  root.dir = meta.dir;
  root.dataset.lang = language;
  root.dataset.font = meta.font ?? 'system';
  document.title = i18n.t('app.title', { ns: 'common' });
};

export const initI18n = async () => {
  const language = resolveInitialLanguage();
  const bootEntries = await Promise.all(
    BOOT_NAMESPACES.map(async (namespace) => [namespace, await loadNamespace(language, namespace)]),
  );

  await i18n.use(globBackend).use(initReactI18next).init({
    lng: language,
    fallbackLng: FALLBACK_LANGUAGE,
    resources: { [language]: Object.fromEntries(bootEntries) },
    ns: [...BOOT_NAMESPACES],
    defaultNS: DEFAULT_NAMESPACE,
    supportedLngs: Object.keys(LANGUAGES),
    partialBundledLanguages: true,
    interpolation: { escapeValue: false },
    returnNull: false,
    react: { useSuspense: true },
  });

  applyLanguage(language);
  storage.set(STORAGE_KEYS.language, language);
  if (readLanguageFromUrl()) storage.set(STORAGE_KEYS.languageChosen, '1');

  return language;
};

/**
 * تغییر زبان در زمان اجرا — بدون ریلود؛ `<html dir>` هم عوض می‌شود.
 *
 * ⚠️ هر نام‌فضایی که تا حالا استفاده شده در `i18n.options.ns` ثبت شده است و
 * `changeLanguage` همان‌ها را پیش از اعلام `languageChanged` بارگذاری می‌کند؛
 * پس صفحهٔ جاری فلش بارگذاری نمی‌گیرد و نام‌فضاهای استفاده‌نشده همچنان تنبل
 * می‌مانند.
 */
export const setLanguage = async (language, options = {}) => {
  if (!isSupportedLanguage(language)) return i18n.language;

  const { userInitiated = true } = options;

  await i18n.changeLanguage(language);
  applyLanguage(language);
  storage.set(STORAGE_KEYS.language, language);
  if (userInitiated) storage.set(STORAGE_KEYS.languageChosen, '1');

  return language;
};

/** ترجمهٔ خارج از React (toast، هندلر خطا، پیام‌های سرویس). */
export const t = (key, options) => i18n.t(key, options);

export default i18n;
