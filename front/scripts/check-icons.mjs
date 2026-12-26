#!/usr/bin/env node
/**
 * check-icons.mjs — هم‌گامی فهرست آیکون‌های مصرف‌شده با مانیفست subset فونت.
 *
 * چرا: فونت Material Symbols اصلی ~۳٫۴ مگابایت است و کامل در باندل می‌نشیند.
 * نسخهٔ subset فقط گلیف آیکون‌های همین مانیفست را دارد؛ اگر آیکون تازه‌ای در
 * کد بیاید و در مانیفست نباشد، در رابط کاربری متن لاتین (نام آیکون) دیده
 * می‌شود. این اسکریپت همان لحظه در CI شکست می‌خورد.
 *
 * چه جاهایی اسکن می‌شود (src/**\/*.{js,jsx,json}):
 *   ۱) متن ثابت داخل <span className="...material-symbols-outlined...">name</span>
 *   ۲) prop مستقیم icon="name" (مثل <TitleCell icon="school" />)
 *   ۳) فیلدهای شیء با هر پیشوند/پسوندی مثل icon:/trendIcon:/iconName: 'name'
 *   ۴) <Icon name="x" /> — کلیدهای ALIASES هم به مقدار متریال نگاشت می‌شوند
 *
 * استفاده (از پوشهٔ front):
 *   node scripts/check-icons.mjs           ← بررسی (CI)
 *   node scripts/check-icons.mjs --update  ← بازنویسی مانیفست پس از افزودن آیکون
 *   npm run icons:subset                   ← ساخت دوبارهٔ فونت از مانیفست
 *
 * منبع نام‌های معتبر گلیف، فونت کامل است (scripts/fonts)؛ این اسکریپت فقط
 * «کد ↔ مانیفست» را نگه می‌دارد. راهنما: docs/ICONS.md
 */
import { readdir, readFile, writeFile } from 'node:fs/promises';
import path from 'node:path';
import process from 'node:process';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const SRC_DIR = path.join(ROOT, 'src');
const ICON_COMPONENT = path.join(ROOT, 'src/shared/ui/Icon.jsx');
const MANIFEST = path.join(ROOT, 'src/shared/ui/icon-names.txt');

const SOURCE_EXTENSIONS = new Set(['.js', '.jsx', '.json']);
const ICON_NAME = /^[a-z][a-z0-9_]*$/;

const update = process.argv.includes('--update');
const failures = [];
const warnings = [];

const relative = (file) => path.relative(ROOT, file).split(path.sep).join('/');

/** همهٔ فایل‌های مبدأ زیر src (بدون node_modules). */
const walk = async (dir, out = []) => {
  const entries = await readdir(dir, { withFileTypes: true });

  for (const entry of entries) {
    const full = path.join(dir, entry.name);

    if (entry.isDirectory()) {
      await walk(full, out);
    } else if (SOURCE_EXTENSIONS.has(path.extname(entry.name))) {
      out.push(full);
    }
  }

  return out;
};

/** نقشهٔ ALIASES از خود کامپوننت — کلید داخلی ← نام متریال. */
const readAliases = async () => {
  const text = await readFile(ICON_COMPONENT, 'utf8');
  const block = text.match(/const ALIASES\s*=\s*\{([\s\S]*?)\n\};/);
  const aliases = new Map();

  if (!block) return aliases;

  for (const match of block[1].matchAll(/([A-Za-z0-9_]+)\s*:\s*'([a-z0-9_]+)'/g)) {
    aliases.set(match[1], match[2]);
  }

  return aliases;
};

const collect = (text, aliases, found) => {
  const add = (name) => {
    if (ICON_NAME.test(name)) found.add(name);
  };

  /* ۱) بدنهٔ اسپن آیکون: متن ثابت و عبارت‌هایی مثل {pending ? 'progress_activity' : 'sms'} */
  for (const match of text.matchAll(/<span\b[^>]*material-symbols-outlined[^>]*>([\s\S]*?)<\/span>/g)) {
    const body = match[1].trim();
    if (ICON_NAME.test(body)) add(body);

    /* فقط نتیجهٔ شرطی‌ها؛ رشته‌های مقایسه مثل === 'rejected' آیکون نیستند. */
    for (const literal of body.matchAll(/[?:]\s*(?:'([a-z][a-z0-9_]*)'|"([a-z][a-z0-9_]*)")/g)) {
      add(literal[1] ?? literal[2]);
    }
  }

  /* ۲) propهای آیکون: icon="x"، emptyIcon="x"، accountIcon="x" … */
  for (const match of text.matchAll(/\b\w*[Ii]con\w*="([a-z][a-z0-9_]*)"/g)) {
    add(match[1]);
  }

  /* ۳) فیلد شیء: icon:, trendIcon:, iconName: … */
  for (const match of text.matchAll(/\b\w*[Ii]con\w*\s*:\s*['"]([a-z][a-z0-9_]*)['"]/g)) {
    add(match[1]);
  }

  /* ۴) <Icon name="x" /> با ترجمهٔ ALIASES */
  for (const match of text.matchAll(/<Icon\b[^>]*\bname="([^"]+)"/g)) {
    add(aliases.get(match[1]) ?? match[1]);
  }

  /* ۵) نگاشت‌های نوع→آیکون مثل const EMPLOYMENT_TYPE_ICONS = { part_time: 'hourglass_empty' } */
  for (const match of text.matchAll(/\b[A-Za-z0-9_]*[Ii][Cc][Oo][Nn][A-Za-z0-9_]*\s*=\s*(?:Object\.freeze\()?\{([\s\S]*?)\}\s*\)?/g)) {
    for (const literal of match[1].matchAll(/['"]([a-z][a-z0-9_]*)['"]/g)) {
      add(literal[1]);
    }
  }
};

const readManifest = async () => {
  let text;

  try {
    text = await readFile(MANIFEST, 'utf8');
  } catch {
    return null;
  }

  return new Set(
    text
      .split(/\r?\n/)
      .map((line) => line.trim())
      .filter((line) => line && !line.startsWith('#')),
  );
};

const aliases = await readAliases();
const used = new Set(aliases.values());
const files = await walk(SRC_DIR);

for (const file of files) {
  collect(await readFile(file, 'utf8'), aliases, used);
}

const manifest = await readManifest();

if (update || manifest === null) {
  const body = [
    '# آیکون‌های مصرف‌شده در فرانت — منبع subset فونت (npm run icons:subset).',
    '# هر خط را دستی حذف نکن؛ فقط با node scripts/check-icons.mjs --update ساخته/به‌روز می‌شود.',
    ...[...used].sort(),
    '',
  ].join('\n');

  await writeFile(MANIFEST, body, 'utf8');
  console.log(`✔ مانیفست نوشته شد: ${relative(MANIFEST)} (${used.size} آیکون)`);
  process.exit(0);
}

const added = [...used].filter((name) => !manifest.has(name)).sort();
const unused = [...manifest].filter((name) => !used.has(name)).sort();

if (added.length) {
  failures.push(
    `آیکون‌های تازه در کد هستند ولی در مانیفست نیستند:\n    ${added.join(', ')}\n` +
    '    → node scripts/check-icons.mjs --update && npm run icons:subset',
  );
}

if (unused.length) {
  warnings.push(`در مانیفست ولی بدون مصرف ثابت (شاید داینامیک/رزرو): ${unused.join(', ')}`);
}

if (warnings.length) {
  for (const message of warnings) console.warn(`⚠ ${message}`);
}

if (failures.length) {
  for (const message of failures) console.error(`✖ ${message}`);
  process.exit(1);
}

console.log(`✔ آیکون‌ها هم‌گام‌اند (${used.size} آیکون، ${files.length} فایل).`);
