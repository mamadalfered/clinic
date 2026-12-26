#!/usr/bin/env node
/**
 * گاردِ «دادهٔ درون‌خطی» — نسخهٔ ۲ (موج W0).
 *
 * هدف: هیچ دادهٔ اطلاعاتی (رکورد، عدد شمارشی، سری نمودار) در **هیچ فایل
 * فرانت** هاردکد نشود؛ نه فقط در `pages/` بلکه در `components/`، `hooks/` و
 * `constants.js` هم. داده فقط از `services → hooks → API` می‌آید.
 *
 * چرا نسخهٔ ۲: نسخهٔ ۱ فقط `pages/*.jsx` را می‌خواند، بنابراین آرایه‌های
 * نمونه به `constants.js` و `components/` منتقل شدند و از دید گارد خارج شدند
 * (بدهی واقعی: ADS، JOBSEEKERS، DASHBOARD_STATS، EXPO_PRODUCTS و …).
 *
 * قاعده‌ها:
 *   • `inline-array`      — `const x = [ {...}, {...}, {...} ]` (≥۳ شیء).
 *   • `record-array`      — آرایهٔ سطح‌بالا که اعضایش ≥۲ کلید دادهٔ رکوردی دارند.
 *   • `chart-series`      — آرایهٔ نام‌دار `*_BARS` / `*_SERIES` / `*_POINTS`.
 *   • `counted-number`    — عدد فارسی/لاتین + واژهٔ شمارشی در متن.
 *   • `sample-record-text`— نام خاص نمونه (`دکتر …`، `مهندس …`) داخل JSX.
 *
 * استثناها: `scripts/inline-data-allowlist.json` — برای هر فایل `reason`
 * الزامی است؛ اگر فقط بخشی از قاعده‌ها مجاز باشد `rules: ["..."]` بیاور.
 *
 * حالت گزارش: `node scripts/check-no-inline-data.mjs --report` فهرست
 * بدهی را در `front/.preview/static-data-report.md` می‌نویسد و با کد ۰
 * خارج می‌شود (برای برنامه‌ریزی موج‌ها).
 */
import { readFile, readdir, mkdir, writeFile } from 'node:fs/promises';
import { existsSync } from 'node:fs';
import path from 'node:path';
import process from 'node:process';

const ROOT = path.resolve(import.meta.dirname, '..');
const FEATURES_DIR = path.join(ROOT, 'src', 'features');
const ALLOWLIST_FILE = path.join(ROOT, 'scripts', 'inline-data-allowlist.json');
const REPORT_FILE = path.join(ROOT, '.preview', 'static-data-report.md');
const BASELINE_FILE = path.join(ROOT, 'scripts', 'static-data-baseline.json');

/** کلیدهایی که نشان می‌دهند یک شیء «رکورد داده» است، نه متادیتای UI. */
const RECORD_KEYS = [
  'title', 'name', 'displayName', 'fullName', 'price', 'amount', 'status', 'city',
  'province', 'rating', 'ratingAverage', 'image', 'imageUrl', 'coverUrl', 'logoUrl',
  'phone', 'mobile', 'email', 'date', 'createdAt', 'count', 'total', 'quantity',
  'views', 'stock', 'salary', 'category', 'slug', 'address', 'company', 'author',
];

const COUNTER_WORDS = [
  'کاربر', 'کارجو', 'دامداری', 'دام', 'آگهی', 'محصول', 'نمایشگاه', 'مقاله', 'ویدئو',
  'دوره', 'نظر', 'دیدگاه', 'سفارش', 'فاکتور', 'تیکت', 'غرفه', 'ارائه‌دهنده', 'شرکت',
  'بازدید', 'فروش', 'درخواست', 'نوبت', 'گزارش', 'چک‌لیست', 'پیام', 'اعضا', 'عضو',
  'رأس', 'کیلوگرم', 'تن', 'لیتر', 'پلن', 'کسب‌وکار', 'شعبه',
];

const patterns = [

  {
    id: 'chart-series',
    regex: /(?:export\s+)?const\s+\w*(?:BARS|SERIES|POINTS)\w*\s*=\s*\[/g,
    message: 'سری نمودار ثابت در فرانت',
  },
  {
    id: 'counted-number',
    regex: new RegExp(
      `[>«"'\\s\`]([۰-۹0-9][۰-۹0-9,٫]{0,7})\\s+(${COUNTER_WORDS.join('|')})`,
      'g',
    ),
    message: 'عدد شمارشیِ سخت‌کدشده',
  },
  {
    id: 'sample-record-text',
    regex: /(?:دکتر|مهندس)\s+[آ-ی]{2,}\s+[آ-ی]{2,}/g,
    message: 'نام خاص نمونه در متن (باید از API بیاید)',
  },
];

/**
 * خط پایهٔ بدهی (ratchet).
 *
 * تا پایان موج‌های B9–B14 فایل‌هایی که هنوز به API وصل نشده‌اند در
 * `scripts/static-data-baseline.json` با «سقف تعداد» ثبت‌اند؛ گارد فقط
 * **رشد** بدهی را می‌شکند. هر موج باید سطرهای همان فیچر را از خط پایه حذف کند
 * و در B14 فایل باید `{}` شود.
 */
const loadBaseline = async () => {
  if (!existsSync(BASELINE_FILE)) return {};
  return JSON.parse(await readFile(BASELINE_FILE, 'utf8'));
};

const loadAllowlist = async () => {
  if (!existsSync(ALLOWLIST_FILE)) return {};

  try {
    return JSON.parse(await readFile(ALLOWLIST_FILE, 'utf8'));
  } catch {
    console.error('✖ فایل استثناها معتبر نیست:', path.relative(ROOT, ALLOWLIST_FILE));
    process.exit(2);
  }
};

const walk = async (dir) => {
  const entries = await readdir(dir, { withFileTypes: true });
  const files = [];

  for (const entry of entries) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) files.push(...(await walk(full)));
    else if (entry.name.endsWith('.jsx') || entry.name.endsWith('.js')) files.push(full);
  }

  return files;
};

/** شمارش کلیدهای رکوردی در یک قطعهٔ آرایه. */
const recordKeyHits = (chunk) =>
  RECORD_KEYS.filter((key) => new RegExp(`\\b${key}\\s*:`).test(chunk)).length;

/** استخراج دقیق متن یک آرایه از `[` تا `]` متناظر (با احتساب رشته‌ها). */
const sliceArray = (source, openIndex) => {
  let depth = 0;
  let quote = null;

  for (let index = openIndex; index < source.length; index += 1) {
    const char = source[index];
    const previous = source[index - 1];

    if (quote) {
      if (char === quote && previous !== '\\') quote = null;
      continue;
    }

    if (char === "'" || char === '"' || char === '`') {
      quote = char;
      continue;
    }

    if (char === '[') depth += 1;
    else if (char === ']') {
      depth -= 1;
      if (depth === 0) return { text: source.slice(openIndex, index + 1), end: index };
    }
  }

  return { text: source.slice(openIndex), end: source.length };
};

/** آرایه‌های سطح‌بالا/صادرشده‌ای که رکورد داده‌اند (نه برچسب/آیکن/مسیر). */
const findRecordArrays = (source) => {
  const hits = [];
  const regex = /(?:export\s+)?const\s+(\w+)\s*=\s*\[/g;

  for (const match of source.matchAll(regex)) {
    const bracket = (match.index ?? 0) + match[0].length - 1;
    const { text } = sliceArray(source, bracket);
    const objects = (text.match(/\{/g) ?? []).length;

    if (objects < 2) continue;

    const keys = recordKeyHits(text);
    if (keys < 2) continue;

    hits.push({
      rule: 'record-array',
      index: match.index ?? 0,
      name: match[1],
      message: `آرایهٔ رکوردی «${match[1]}» با ${objects} شیء و ${keys} کلید داده`,
    });
  }

  return hits;
};

const isAllowed = (entry, rule) => {
  if (!entry) return false;
  if (Array.isArray(entry.rules) && entry.rules.length > 0) return entry.rules.includes(rule);
  return true;
};

const main = async () => {
  if (!existsSync(FEATURES_DIR)) {
    console.error('✖ پوشهٔ features پیدا نشد.');
    process.exit(2);
  }

  const reportMode = process.argv.includes('--report');
  const allowlist = await loadAllowlist();
  const files = await walk(FEATURES_DIR);

  const violations = [];
  const allowed = new Set();

  for (const file of files) {
    const relative = path.relative(ROOT, file).replaceAll('\\', '/');
    // فایل‌های «فقط متادیتا» عمداً استثنا نیستند؛ قاعده‌ها فقط رکورد را می‌گیرند.
    const source = await readFile(file, 'utf8');
    const lines = source.split('\n');

    const push = (rule, message, index) => {
      const line = source.slice(0, index).split('\n').length;
      const entry = allowlist[relative];

      if (isAllowed(entry, rule)) {
        if (!entry.reason) {
          console.error(`✖ استثنای بدون دلیل: ${relative}`);
          process.exit(2);
        }
        allowed.add(relative);
        return;
      }

      violations.push({
        file: relative,
        line,
        snippet: lines[line - 1]?.trim().slice(0, 140) ?? '',
        rule,
        message,
      });
    };

    for (const hit of findRecordArrays(source)) {
      push(hit.rule, hit.message, hit.index);
    }

    for (const pattern of patterns) {
      for (const match of source.matchAll(pattern.regex)) {
        push(pattern.id, pattern.message, match.index ?? 0);
      }
    }
  }

  if (reportMode) {
    await mkdir(path.dirname(REPORT_FILE), { recursive: true });
    const byFile = new Map();
    for (const violation of violations) {
      const list = byFile.get(violation.file) ?? [];
      list.push(violation);
      byFile.set(violation.file, list);
    }

    const rows = [...byFile.entries()]
      .sort((a, b) => b[1].length - a[1].length)
      .map(([file, list]) => `| \`${file}\` | ${list.length} | ${[...new Set(list.map((v) => v.rule))].join(', ')} |`);

    const report = [
      '# گزارش دادهٔ استاتیک فرانت (W0)',
      '',
      `- فایل‌های بررسی‌شده: ${files.length}`,
      `- فایل‌های دارای دادهٔ اطلاعاتی: ${byFile.size}`,
      `- مجموع موارد: ${violations.length}`,
      `- استثناهای ثبت‌شده: ${allowed.size}`,
      '',
      '| فایل | موارد | قاعده‌ها |',
      '| --- | --- | --- |',
      ...rows,
      '',
      '> این گزارش بدهی موج‌های B9–B14 را فهرست می‌کند؛ هر موج پس از اتصال به API',
      '> باید فایل‌هایش را از این جدول حذف کند.',
    ].join('\n');

    await writeFile(REPORT_FILE, report, 'utf8');

    if (process.argv.includes('--write-baseline')) {
      const snapshot = Object.fromEntries(
        [...byFile.entries()].sort((a, b) => a[0].localeCompare(b[0])).map(([file, list]) => [file, list.length]),
      );
      await writeFile(BASELINE_FILE, `${JSON.stringify(snapshot, null, 2)}\n`, 'utf8');
      console.log(`✔ خط پایه نوشته شد: ${path.relative(ROOT, BASELINE_FILE)}`);
    }
    console.log(
      `✔ گزارش نوشته شد: ${path.relative(ROOT, REPORT_FILE)} (${violations.length} مورد در ${byFile.size} فایل، ${files.length} فایل بررسی شد)`,
    );
    return;
  }

  // ── ratchet: مقایسه با خط پایهٔ بدهی ────────────────────────────────────
  const baseline = await loadBaseline();
  const counts = new Map();
  for (const violation of violations) {
    counts.set(violation.file, (counts.get(violation.file) ?? 0) + 1);
  }

  const regressions = [];
  for (const [file, count] of counts) {
    const cap = baseline[file];
    if (cap === undefined) regressions.push({ file, count, cap: 0 });
    else if (count > cap) regressions.push({ file, count, cap });
  }

  const paidDebt = Object.keys(baseline).filter((file) => !counts.has(file));

  if (paidDebt.length > 0) {
    console.log(`✔ بدهی پرداخت‌شده در ${paidDebt.length} فایل — این سطرها را از خط پایه حذف کن:`);
    for (const file of paidDebt.slice(0, 20)) console.log(`  - ${file}`);
  }
  if (regressions.length > 0) {
    console.error('✖ رشد بدهی دادهٔ استاتیک (خط پایه نقض شد):');
    for (const item of regressions) {
      console.error(`  ${item.file}: ${item.count} مورد (سقف ${item.cap})`);
    }
  }

  if (allowed.size > 0) {
    console.warn(`⚠ ${allowed.size} فایل با استثنای ثبت‌شده:`);
    for (const file of [...allowed].sort()) console.warn(`  - ${file}`);
  }

  if (regressions.length > 0) process.exit(1);

  // ── B14: بدهی باید صفر بماند ────────────────────────────────────────────
  // از پایان موج‌های B9–B14 هیچ سطری در خط پایه نمی‌ماند؛ اگر کسی دوباره
  // فایلی به خط پایه اضافه کند، همین‌جا شکسته می‌شود (سقف واقعی = ۰).
  const leftoverDebt = Object.keys(baseline);

  if (leftoverDebt.length > 0) {
    console.error('✖ خط پایهٔ بدهی باید خالی باشد؛ این فایل‌ها هنوز ثبت شده‌اند:');
    for (const file of leftoverDebt) console.error(`  ${file}: سقف ${baseline[file]}`);
    console.error('  → فایل را به API وصل کن و سطرش را حذف کن (یا با --report --write-baseline بازتولید کن).');
    process.exit(1);
  }

  if (violations.length === 0) {
    console.log(`✔ دادهٔ اطلاعاتی هاردکدشده یافت نشد (${files.length} فایل بررسی شد).`);
    return;
  }

  console.log(
    `✔ بدهی ثبت‌شدهٔ ${counts.size} فایل از خط پایه فراتر نرفت (${violations.length} مورد باقی‌مانده).`,
  );

};

main().catch((error) => {
  console.error('✖ خطای اجرای گارد:', error.message);
  process.exit(2);
});
