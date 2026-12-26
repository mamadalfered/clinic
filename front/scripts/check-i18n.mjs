#!/usr/bin/env node
/**
 * check-i18n.mjs — هم‌گامی کاتالوگ‌های زبان.
 *
 * چه چیزی را می‌سنجد:
 *   ۱) هر زبان `languages.json` پوشهٔ `locales/<code>` دارد و برعکس.
 *   ۲) فایل‌های نام‌فضا (common/auth/site/errors) در همهٔ زبان‌ها یکی‌اند.
 *   ۳) مجموعهٔ کلیدها دقیقاً یکی است — کلید ترجمه‌نشده یا اضافه مجاز نیست.
 *   ۴) متن هیچ کلیدی خالی نیست.
 *   ۵) placeholderهای `{{name}}` بین زبان‌ها یکی‌اند (جابه‌جایی/حذف پارامتر
 *      در ترجمه، خطای زمان اجرا می‌سازد).
 *
 * استفاده (از پوشهٔ front): node scripts/check-i18n.mjs
 * افزودن زبان: locales/<code> را از en کپی کن، ترجمه کن، در languages.json
 * ثبت کن؛ سپس همین اسکریپت باید سبز شود. راهنما: docs/I18N.md
 */
import { readdir, readFile } from 'node:fs/promises';
import path from 'node:path';
import process from 'node:process';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const I18N_DIR = path.join(ROOT, 'src/core/i18n');
const LOCALES_DIR = path.join(I18N_DIR, 'locales');
const REGISTRY_FILE = path.join(I18N_DIR, 'languages.json');

const REQUIRED_META = [
  'label', 'nativeLabel', 'dir', 'intl', 'calendar', 'digits', 'currency', 'font', 'status',
];
const DIRECTIONS = new Set(['rtl', 'ltr']);
const STATUSES = new Set(['draft', 'ready']);

const failures = [];
const fail = (message) => failures.push(message);

const relative = (file) => path.relative(ROOT, file).split(path.sep).join('/');

const readJson = async (file) => {
  const text = await readFile(file, 'utf8');

  try {
    return JSON.parse(text);
  } catch (error) {
    fail(`${relative(file)}: JSON نامعتبر — ${error.message}`);
    return null;
  }
};

const listNamespaces = async (language) => {
  const files = await readdir(path.join(LOCALES_DIR, language));
  return files.filter((file) => file.endsWith('.json')).map((file) => file.slice(0, -'.json'.length)).sort();
};

/** کلیدهای تودرتو → نقشهٔ «a.b.c» به مقدار. */
const flatten = (value, prefix = '', out = new Map()) => {
  if (value && typeof value === 'object' && !Array.isArray(value)) {
    for (const [key, child] of Object.entries(value)) {
      flatten(child, prefix ? `${prefix}.${key}` : key, out);
    }
  } else {
    out.set(prefix, value);
  }

  return out;
};

const placeholders = (value) => new Set(
  typeof value === 'string'
    ? [...value.matchAll(/\{\{\s*([\w.]+)\s*\}\}/g)].map((match) => match[1])
    : [],
);

const registry = await readJson(REGISTRY_FILE);

if (!registry) {
  console.error('✖ languages.json خوانده نشد؛ بررسی i18n متوقف شد.');
  process.exit(1);
}

const languages = Object.entries(registry.items ?? {});

if (languages.length === 0) {
  fail('languages.json هیچ زبانی ندارد.');
}

for (const [code, meta] of languages) {
  for (const field of REQUIRED_META) {
    if (!meta[field]) fail(`languages.json → «${code}»: فیلد «${field}» خالی است.`);
  }

  if (meta.dir && !DIRECTIONS.has(meta.dir)) {
    fail(`languages.json → «${code}»: dir باید rtl یا ltr باشد (مقدار: ${meta.dir}).`);
  }

  if (meta.status && !STATUSES.has(meta.status)) {
    fail(`languages.json → «${code}»: status باید draft یا ready باشد (مقدار: ${meta.status}).`);
  }
}

if (!registry.items?.[registry.default]) fail(`زبان پیش‌فرض «${registry.default}» در items نیست.`);
if (!registry.items?.[registry.fallback]) fail(`زبان fallback «${registry.fallback}» در items نیست.`);

const folders = (await readdir(LOCALES_DIR, { withFileTypes: true }))
  .filter((entry) => entry.isDirectory())
  .map((entry) => entry.name);

for (const folder of folders) {
  if (!registry.items?.[folder]) fail(`پوشهٔ locales/${folder} در languages.json ثبت نشده است.`);
}

for (const [code] of languages) {
  if (!folders.includes(code)) {
    fail(`زبان «${code}» در languages.json هست ولی پوشهٔ locales/${code} وجود ندارد.`);
  }
}

const defaultLanguage = registry.default;
let defaultNamespaces = [];

if (folders.includes(defaultLanguage)) {
  defaultNamespaces = await listNamespaces(defaultLanguage);
}

if (defaultNamespaces.length === 0) {
  fail(`locales/${defaultLanguage}: هیچ فایل نام‌فضایی ندارد.`);
}

let keyCount = 0;

for (const namespace of defaultNamespaces) {
  const data = await readJson(path.join(LOCALES_DIR, defaultLanguage, `${namespace}.json`));
  if (!data) continue;

  const keys = flatten(data);
  keyCount += keys.size;

  for (const [key, value] of keys) {
    if (typeof value !== 'string' || value.trim() === '') {
      fail(`${defaultLanguage}/${namespace}: کلید «${key}» متن خالی یا غیررشته دارد.`);
    }
  }
}

for (const [code] of languages) {
  if (code === defaultLanguage || !folders.includes(code)) continue;

  const namespaces = await listNamespaces(code);

  for (const namespace of defaultNamespaces) {
    if (!namespaces.includes(namespace)) {
      fail(`locales/${code}: فایل «${namespace}.json» کم است.`);
    }
  }

  for (const namespace of namespaces) {
    if (!defaultNamespaces.includes(namespace)) {
      fail(`locales/${code}: فایل «${namespace}.json» در زبان پیش‌فرض نیست.`);
      continue;
    }

    const base = flatten(await readJson(path.join(LOCALES_DIR, defaultLanguage, `${namespace}.json`)) ?? {});
    const translated = flatten(await readJson(path.join(LOCALES_DIR, code, `${namespace}.json`)) ?? {});

    for (const [key, baseValue] of base) {
      if (!translated.has(key)) {
        fail(`${code}/${namespace}: کلید «${key}» ترجمه نشده است.`);
        continue;
      }

      const value = translated.get(key);

      if (typeof value !== 'string' || value.trim() === '') {
        fail(`${code}/${namespace}: کلید «${key}» متن خالی یا غیررشته دارد.`);
        continue;
      }

      const expected = placeholders(baseValue);
      const actual = placeholders(value);
      const missing = [...expected].filter((name) => !actual.has(name));
      const extra = [...actual].filter((name) => !expected.has(name));

      if (missing.length > 0) {
        fail(`${code}/${namespace}: «${key}» placeholder ندارد: ${missing.map((n) => `{{${n}}}`).join(', ')}`);
      }

      if (extra.length > 0) {
        fail(`${code}/${namespace}: «${key}» placeholder اضافه دارد: ${extra.map((n) => `{{${n}}}`).join(', ')}`);
      }
    }

    for (const key of translated.keys()) {
      if (!base.has(key)) {
        fail(`${code}/${namespace}: کلید «${key}» در زبان پیش‌فرض نیست.`);
      }
    }
  }
}

if (failures.length > 0) {
  console.error(`✖ بررسی i18n: ${failures.length} ایراد`);
  for (const message of failures) console.error(`  • ${message}`);
  process.exit(1);
}

console.log(
  `✔ کاتالوگ‌های i18n هم‌گام‌اند (${languages.length} زبان × ${defaultNamespaces.length} نام‌فضا، ${keyCount} کلید).`,
);
