#!/usr/bin/env node
/**
 * check-feature-structure.mjs — آناتومی فیچرها را می‌سنجد.
 *
 * قاعده (front/docs/ARCHITECTURE.md §ساختار فیچر):
 *   features/<name>/
 *     components/   قطعه‌های قابل استفادهٔ مجدد همان فیچر
 *     hooks/        useQuery/useMutation و منطق تعاملی
 *     pages/        فقط ترکیب: چیدمان + صدا زدن هوک/کامپوننت
 *     schemas/      اعتبارسنجی فرم‌ها با zod
 *     services/     فقط فراخوانی API (buildUrl، پارامترها)
 *
 * چه چیزی خطاست (خروج ۱):
 *   ۱) پوشه/فایل ناشناخته در ریشهٔ فیچر.
 *   ۲) صفحه‌ای که مستقیم `core/api/http` یا `axios` را import کند.
 *   ۳) صفحهٔ بزرگ‌تر از سقف خط (پیش‌فرض ۳۵۰) بدون استثنای ثبت‌شده.
 *   ۴) فیچری که `services/` دارد ولی `hooks/` ندارد (یعنی صفحه مستقیم
 *      سرویس را صدا می‌زند و کش/خطا/لودینگ تکرار می‌شود).
 *
 * چه چیزی هشدار است (خروج ۰، بدهی):
 *   - صفحه‌ای که مستقیم سرویس همان فیچر را import کند (باید از hooks بگذرد).
 *   - فیچر بدون components وقتی صفحه‌اش از سقف گذشته (خودش خطاست) یا
 *     صفحه‌هایش فقط ۸۰٪ مارکاپ تکراری دارند (دستی بررسی شود).
 *
 * استفاده:
 *   node scripts/check-feature-structure.mjs            # بررسی
 *   node scripts/check-feature-structure.mjs --update   # بازتولید baseline
 */
import { readdir, readFile, writeFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const FEATURES_DIR = path.join(ROOT, 'src/features');
const BASELINE_PATH = path.join(ROOT, 'scripts/structure-baseline.json');

const PAGE_LINE_LIMIT = 350;
const ALLOWED_DIRS = new Set(['components', 'hooks', 'pages', 'schemas', 'services']);
const ALLOWED_ROOT_FILES = new Set(['constants.js', 'index.js']);

const errors = [];
const warnings = [];

const readJson = async (file, fallback) => {
  try {
    return JSON.parse(await readFile(file, 'utf8'));
  } catch {
    return fallback;
  }
};

const baseline = await readJson(BASELINE_PATH, { pages: {}, serviceImports: {}, notes: {} });
const isExempt = (group, key) => Object.hasOwn(baseline[group] ?? {}, key);

const walk = async (dir) => {
  const entries = await readdir(dir, { withFileTypes: true });
  const files = [];

  for (const entry of entries) {
    const full = path.join(dir, entry.name);

    if (entry.isDirectory()) {
      files.push(...await walk(full));
    } else if (entry.isFile()) {
      files.push(full);
    }
  }

  return files;
};

const relative = (file) => path.relative(ROOT, file).replaceAll('\\', '/');

const looksLikeForm = (source) =>
  /<form[\s>]/.test(source) && /<(input|textarea|select)[\s>]/.test(source);

const featureDirs = (await readdir(FEATURES_DIR, { withFileTypes: true }))
  .filter((entry) => entry.isDirectory())
  .map((entry) => entry.name)
  .sort();

const discovered = { pages: {}, serviceImports: {}, notes: {} };

for (const feature of featureDirs) {
  const featurePath = path.join(FEATURES_DIR, feature);
  const entries = await readdir(featurePath, { withFileTypes: true });
  const subDirs = new Set();

  for (const entry of entries) {
    if (entry.isDirectory()) {
      subDirs.add(entry.name);

      if (!ALLOWED_DIRS.has(entry.name)) {
        errors.push(`features/${feature}/${entry.name}: پوشهٔ ناشناخته (مجاز: ${[...ALLOWED_DIRS].join(', ')})`);
      }

      continue;
    }

    if (!ALLOWED_ROOT_FILES.has(entry.name)) {
      errors.push(`features/${feature}/${entry.name}: فایل ریشهٔ فیچر (فقط ${[...ALLOWED_ROOT_FILES].join(', ')} مجاز است)`);
    }
  }

  if (subDirs.has('services') && !subDirs.has('hooks')) {
    errors.push(`features/${feature}: services/ دارد ولی hooks/ ندارد — صفحات باید از هوک استفاده کنند.`);
  }

  const pageFiles = subDirs.has('pages')
    ? (await readdir(path.join(featurePath, 'pages')))
        .filter((name) => name.endsWith('.jsx'))
        .sort()
    : [];

  for (const pageName of pageFiles) {
    const file = path.join(featurePath, 'pages', pageName);
    const fileKey = relative(file);
    const source = await readFile(file, 'utf8');
    const lines = source.split(/\r?\n/).length;

    if (lines > PAGE_LINE_LIMIT && !isExempt('pages', fileKey)) {
      errors.push(
        `${fileKey}: ${lines} خط > سقف ${PAGE_LINE_LIMIT}. قطعه‌های JSX را به components/ و منطق را به hooks/ منتقل کن.`,
      );
    }

    if (lines > PAGE_LINE_LIMIT) {
      discovered.pages[fileKey] = lines;
    }

    if (/@\/core\/api\/http|from ['"]axios['"]/.test(source)) {
      errors.push(`${fileKey}: فراخوانی مستقیم HTTP در صفحه — از services/ + hooks/ استفاده کن.`);
    }

    const ownService = new RegExp(`@/features/${feature}/services/`);

    if (ownService.test(source)) {
      const key = `${feature}/${pageName}`;
      discovered.serviceImports[key] = true;

      if (!isExempt('serviceImports', key)) {
        warnings.push(`${fileKey}: مستقیم از services/ ایمپورت می‌کند؛ بهتر است هوک واسطه باشد.`);
      }
    }

    if (looksLikeForm(source)) {
      const hasSchema = subDirs.has('schemas');

      if (!hasSchema) {
        discovered.notes[`${feature}/${pageName}`] = 'form-without-schemas';
        warnings.push(`${fileKey}: فرم دارد ولی features/${feature}/schemas/ خالی است (اعتبارسنجی با zod).`);
      }
    }
  }
}

if (process.argv.includes('--update')) {
  await writeFile(
    BASELINE_PATH,
    `${JSON.stringify({ pages: discovered.pages, serviceImports: discovered.serviceImports, notes: discovered.notes }, null, 2)}\n`,
    'utf8',
  );
  console.log(`baseline بازنویسی شد: ${relative(BASELINE_PATH)}`);
}

for (const warning of warnings) {
  console.warn(`⚠ ${warning}`);
}

if (errors.length > 0) {
  console.error(`\n✖ ${errors.length} خطای ساختار فیچر:`);
  errors.forEach((error) => console.error(`  - ${error}`));
  process.exit(1);
}

console.log(`✔ ساختار ${featureDirs.length} فیچر سالم است (${warnings.length} هشدار بدهی).`);
