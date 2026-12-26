#!/usr/bin/env node
/*
  بودجهٔ باندل — گارد رگرسیون کارایی سمت مرورگر.
  --------------------------------------------------------------------------
  چرا این اسکریپت وجود دارد: هیچ خطای کامپایل/تستی وقتی یک وابستگی سنگین به
  چانک اولیه اضافه شود رخ نمی‌دهد؛ فقط کاربر موبایل چند صد کیلوبایت بیشتر
  دانلود می‌کند. این اسکریپت پس از `npm run build` (postbuild) اجرا می‌شود و
  سقف‌های gzip را می‌شکند تا افت بی‌صدای کارایی به تست تبدیل شود.

  سنجه‌ها:
    ۱) JS اولیه (script + modulepreload در index.html) — چیزی که پیش از اولین
       تعامل دانلود می‌شود.
    ۲) CSS اولیه (stylesheetهای index.html).
    ۳) مجموع JS/CSS کل اپ (شامل چانک‌های lazy).
    ۴) بزرگ‌ترین چانک JS تکی (خام) — جلوگیری از یک chunk چند مگابایتی.
    ۵) فونت آیکون Material Symbols (خام) — با subset کوچک نگه داشته شود.

  سقف‌ها از اندازهٔ اندازه‌گیری‌شده در آبان ۱۴۰۴ با ~۱۰–۱۵٪ حاشیه تعیین شده‌اند.
  اگر تغییر عمدی باعث عبور شد، عدد را با دلیل به‌روز کنید؛ سقف را بی‌دلیل
  بالا نبرید.
*/

import { readFile, readdir, stat } from 'node:fs/promises';
import path from 'node:path';
import { gzipSync } from 'node:zlib';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const DIST = path.join(ROOT, 'dist');
const ASSETS = path.join(DIST, 'assets');

const KB = 1024;
const BUDGETS = {
  initialJsGzip: 180 * KB,
  initialCssGzip: 25 * KB,
  // 780: 750 پایه (کاتالوگ، رسانه، درخواست تبلیغات، چت/نوبت، کارت‌های مشارکت
  // خبری، پروفایل کارجو و کارت‌های تیکت) + ۳۰ برای پنل پذیرش کلینیک
  // (نوبت‌ها، بیماران، پزشکان و برنامهٔ حضور — فیچر care).
  totalJsGzip: 780 * KB,
  totalCssGzip: 30 * KB,
  largestChunkRaw: 320 * KB,
  iconFontRaw: 200 * KB,
};

const formatKb = (bytes) => `${(bytes / KB).toFixed(1)} KB`;

const readAsset = async (relative) => {
  const absolute = path.join(DIST, relative.replace(/^\//, ''));

  try {
    return await readFile(absolute);
  } catch {
    console.error(`✘ فایل ارجاع‌شده در index.html پیدا نشد: ${relative}`);
    console.error('  ابتدا `npm run build` را اجرا کنید.');
    process.exit(1);
  }
};

const walk = async (directory) => {
  const entries = await readdir(directory, { withFileTypes: true });
  const files = [];

  for (const entry of entries) {
    const full = path.join(directory, entry.name);
    if (entry.isDirectory()) files.push(...(await walk(full)));
    else files.push(full);
  }

  return files;
};

let indexHtml;

try {
  indexHtml = await readFile(path.join(DIST, 'index.html'), 'utf8');
} catch {
  console.error('✘ پوشهٔ dist پیدا نشد (یا index.html ندارد).');
  console.error('  ابتدا `npm run build` را اجرا کنید؛ این اسکریپت بعد از build اجرا می‌شود.');
  process.exit(1);
}

const htmlRefs = [...indexHtml.matchAll(/(?:src|href)="(\/assets\/[^"]+)"/g)]
  .map((match) => match[1])
  .filter((ref) => ref.endsWith('.js') || ref.endsWith('.css'));

const initial = { js: 0, css: 0 };

for (const ref of htmlRefs) {
  const gzip = gzipSync(await readAsset(ref)).length;
  if (ref.endsWith('.js')) initial.js += gzip;
  else initial.css += gzip;
}

const assetFiles = (await walk(ASSETS)).filter(
  (file) => file.endsWith('.js') || file.endsWith('.css'),
);

let totalJs = 0;
let totalCss = 0;
const chunks = [];

for (const file of assetFiles) {
  const buffer = await readFile(file);
  const gzip = gzipSync(buffer).length;

  if (file.endsWith('.js')) {
    totalJs += gzip;
    chunks.push({ name: path.relative(DIST, file), raw: buffer.length });
  } else {
    totalCss += gzip;
  }
}

chunks.sort((a, b) => b.raw - a.raw);

const iconFontPath = path.join(ASSETS, 'fonts', 'material-symbols-outlined.woff2');
let iconFontRaw = 0;

try {
  iconFontRaw = (await stat(iconFontPath)).size;
} catch {
  console.error('✘ فونت آیکون پیدا نشد: assets/fonts/material-symbols-outlined.woff2');
  process.exit(1);
}

const results = [
  ['JS اولیه (gzip)', initial.js, BUDGETS.initialJsGzip],
  ['CSS اولیه (gzip)', initial.css, BUDGETS.initialCssGzip],
  ['مجموع JS (gzip)', totalJs, BUDGETS.totalJsGzip],
  ['مجموع CSS (gzip)', totalCss, BUDGETS.totalCssGzip],
  ['بزرگ‌ترین چانک JS (خام)', chunks[0].raw, BUDGETS.largestChunkRaw],
  ['فونت آیکون (خام)', iconFontRaw, BUDGETS.iconFontRaw],
];

let failed = false;

for (const [label, value, budget] of results) {
  const ok = value <= budget;
  if (!ok) failed = true;
  console.log(
    `${ok ? '✔' : '✘'} ${label}: ${formatKb(value)} از سقف ${formatKb(budget)}`,
  );
}

if (failed) {
  console.error('\n✘ بودجهٔ باندل رد شد.\n');
  console.error('  بزرگ‌ترین چانک‌های JS:');
  chunks.slice(0, 8).forEach((chunk) => {
    console.error(`    - ${chunk.name} (${formatKb(chunk.raw)})`);
  });
  console.error('\n  سقف‌ها در front/scripts/check-bundle-budget.mjs تعریف شده‌اند.');
  console.error('  اگر افزایش عمدی است، سقف را با دلیل مستند به‌روز کنید.');
  process.exit(1);
}

console.log('\n✔ بودجهٔ باندل رعایت شد.');