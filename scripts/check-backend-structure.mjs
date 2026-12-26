#!/usr/bin/env node
/**
 * check-backend-structure.mjs — هم‌خوانی چیدمان بک‌اند با مستند معماری.
 *
 * قاعده (`backend/docs/ARCHITECTURE.md §۶ الگوی فیچر`):
 *   Features/<Name>/
 *   ├── DTOs/<Name>Dtos.cs
 *   ├── Validators/<Name>Validators.cs
 *   ├── UseCases/<UseCase>.cs        (هر UseCase یک فایل)
 *   ├── <Name>Mapper.cs
 *   └── <Name>ServiceRegistration.cs
 *
 * خطاها:
 *   ۱) فایل تجمیعی `*Feature.cs` در ریشهٔ فیچر Application (باید شکسته شود).
 *   ۲) فیچر Application بدون `*ServiceRegistration.cs` (UseCaseها ثبت نمی‌شوند).
 *   ۳) نام پوشهٔ فیچر در Core که در Application نیست (و برعکس) — نشانهٔ
 *      ناهم‌خوانی دامنه/کاربرد.
 *   ۴) کنترلر بزرگ‌تر از ۲۲۰ خط (منطق باید در UseCase باشد).
 *
 * استفاده:
 *   node scripts/check-backend-structure.mjs
 *   node scripts/check-backend-structure.mjs --update   # بازتولید baseline
 */
import { readdir, readFile, writeFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const APP = path.join(ROOT, 'backend/2.Application/Clinic.Application/Features');
const CORE = path.join(ROOT, 'backend/1.Core/Clinic.Core/Features');
const CTRL = path.join(ROOT, 'backend/4.EndPoints/Clinic.API/Controllers');
const BASELINE = path.join(ROOT, 'scripts/backend-structure-baseline.json');
const CONTROLLER_LIMIT = 220;

const errors = [];
const warnings = [];

const readJson = async (file, fallback) => {
  try {
    return JSON.parse(await readFile(file, 'utf8'));
  } catch {
    return fallback;
  }
};

const dirs = async (dir) =>
  (await readdir(dir, { withFileTypes: true }))
    .filter((entry) => entry.isDirectory())
    .map((entry) => entry.name)
    .sort();

const baseline = await readJson(BASELINE, { monoliths: {}, controllers: {} });
const isExempt = (group, key) => Object.hasOwn(baseline[group] ?? {}, key);

const discovered = { monoliths: {}, controllers: {} };
const appFeatures = await dirs(APP);
const coreFeatures = await dirs(CORE);

for (const feature of appFeatures) {
  const featurePath = path.join(APP, feature);
  const files = (await readdir(featurePath, { withFileTypes: true }))
    .filter((entry) => entry.isFile())
    .map((entry) => entry.name);

  const monolith = files.find((name) => name.endsWith('Feature.cs'));
  const relative = `backend/2.Application/Clinic.Application/Features/${feature}/${monolith}`;

  if (monolith) {
    discovered.monoliths[relative] = true;

    if (!isExempt('monoliths', relative)) {
      errors.push(`${relative}: فایل تجمیعی — DTO/UseCase/Mapper را در پوشه‌های جدا بگذار.`);
    } else {
      warnings.push(`${relative}: بدهی ثبت‌شده (باید به الگوی فیچر شکسته شود).`);
    }
  }

  if (!files.some((name) => name.endsWith('ServiceRegistration.cs'))) {
    errors.push(`features/${feature}: \`${feature}ServiceRegistration.cs\` ندارد (UseCaseها ثبت نمی‌شوند).`);
  }
}

/*
 * قاعدهٔ صفحه‌بندی (ARCHITECTURE.md §۷ قاعدهٔ ۶): مخزن‌ها skip/take می‌گیرند،
 * پس پاس‌دادن `page` خام به ListAsync صفحهٔ اول را خالی برمی‌گرداند. این
 * بررسی همان خطای واقعی `/api/expos` را در آینده می‌گیرد.
 */
const walk = async (dir) => {
  const entries = await readdir(dir, { withFileTypes: true });
  const result = [];

  for (const entry of entries) {
    const full = path.join(dir, entry.name);

    if (entry.isDirectory()) result.push(...(await walk(full)));
    else if (entry.name.endsWith('.cs')) result.push(full);
  }

  return result;
};

for (const file of await walk(APP)) {
  const source = await readFile(file, 'utf8');
  const relative = path.relative(ROOT, file).replace(/\\/g, '/');

  if (/ListAsync\([^;]{0,240}?\bpage\b\s*,/s.test(source)
      && /ListAsync\([^;]{0,240}?\bskip\b/s.test(source) === false) {
    errors.push(`${relative}: \`page\` خام به \`ListAsync\` پاس شده؛ skip را از page حساب کن.`);
  }
}

for (const feature of coreFeatures) {
  const subDirs = await dirs(path.join(CORE, feature));
  const unexpected = subDirs.filter((name) => !['Entities', 'Interfaces'].includes(name));

  if (unexpected.length > 0) {
    errors.push(`1.Core/Features/${feature}: پوشهٔ غیرمنتظره [${unexpected.join(', ')}] — فقط Entities/Interfaces.`);
  }
}

const coreOnly = coreFeatures.filter((name) => !appFeatures.includes(name));
const appOnly = appFeatures.filter((name) => !coreFeatures.includes(name));

if (coreOnly.length > 0) warnings.push(`Core بدون Application: ${coreOnly.join(', ')}`);
if (appOnly.length > 0) warnings.push(`Application بدون Core: ${appOnly.join(', ')}`);

const controllers = (await readdir(CTRL)).filter((name) => name.endsWith('.cs'));

for (const controller of controllers) {
  const file = path.join(CTRL, controller);
  const lines = (await readFile(file, 'utf8')).split(/\r?\n/).length;

  if (lines > CONTROLLER_LIMIT) {
    discovered.controllers[controller] = lines;

    if (!isExempt('controllers', controller)) {
      errors.push(`Controllers/${controller}: ${lines} خط > ${CONTROLLER_LIMIT}؛ منطق را به UseCase ببر.`);
    }
  }
}

if (process.argv.includes('--update')) {
  await writeFile(BASELINE, `${JSON.stringify(discovered, null, 2)}\n`, 'utf8');
  console.log(`baseline بازنویسی شد: scripts/backend-structure-baseline.json`);
}

warnings.forEach((warning) => console.warn(`⚠ ${warning}`));

if (errors.length > 0) {
  console.error(`\n✖ ${errors.length} خطای ساختار بک‌اند:`);
  errors.forEach((error) => console.error(`  - ${error}`));
  process.exit(1);
}

console.log(`✔ ساختار بک‌اند سالم است (${appFeatures.length} فیچر Application، ${controllers.length} کنترلر، ${warnings.length} هشدار).`);
