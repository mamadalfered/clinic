#!/usr/bin/env node
/*
  بررسی مرزهای معماری.
  --------------------------------------------------------------------------
  ESLint نمی‌تواند «کدام ماژول اجازه دارد کدام را import کند» را خوب بررسی
  کند؛ این اسکریپت دقیقاً همان قواعدی را اجرا می‌کند که در docs/ARCHITECTURE
  نوشته شده‌اند و در CI با `npm run check` اجرا می‌شود.

  قواعد:
    ۱) axios فقط در src/core/api/**
    ۲) فیچرها هرگز فیچر دیگر را import نمی‌کنند
    ۳) shared هرگز فیچرها را import نمی‌کند
    ۴) فیچرها هرگز src/app را import نمی‌کنند
    ۵) localStorage فقط در src/core/storage.js
    ۶) فیچرها هرگز مستقیم به http.js وابسته نمی‌شوند (فقط از services خودشان)
*/

import { readdir, readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const SRC = path.join(ROOT, 'src');

const toPosix = (value) => value.split(path.sep).join('/');

async function walk(directory) {
  const entries = await readdir(directory, { withFileTypes: true });
  const files = [];

  for (const entry of entries) {
    const fullPath = path.join(directory, entry.name);

    if (entry.isDirectory()) files.push(...(await walk(fullPath)));
    else if (/\.(js|jsx)$/.test(entry.name)) files.push(fullPath);
  }

  return files;
}

const IMPORT_PATTERN = /(?:from\s*|import\s*\(\s*)['"]([^'"]+)['"]/g;

/** حذف توضیحات تا ذکر یک واژه در کامنت، نقض مرز شمرده نشود. */
const stripComments = (source) =>
  source.replace(/\/\*[\s\S]*?\*\//g, '').replace(/^\s*\/\/.*$/gm, '');

/** فیچرهای «ترکیب‌کننده» اجازه دارند از فیچرهای دیگر بخوانند. */
const COMPOSITION_FEATURES = new Set(['dashboard']);

const resolveImport = (specifier, fromFile) => {
  if (specifier.startsWith('@/')) return `src/${specifier.slice(2)}`;
  if (specifier.startsWith('.')) {
    return toPosix(path.posix.normalize(path.posix.join(path.posix.dirname(fromFile), specifier)));
  }
  return specifier;
};

const featureOf = (file) => file.match(/^src\/features\/([^/]+)\//)?.[1] ?? null;

const violations = [];

const check = (file, rule, detail) => {
  violations.push({ file, rule, detail });
};

const files = await walk(SRC);

for (const absolute of files) {
  const relative = toPosix(path.relative(ROOT, absolute));
  const rawSource = await readFile(absolute, 'utf8');
  const source = stripComments(rawSource);
  const ownFeature = featureOf(relative);

  for (const match of source.matchAll(IMPORT_PATTERN)) {
    const specifier = match[1];
    const resolved = resolveImport(specifier, relative);

    if (specifier === 'axios' && !relative.startsWith('src/core/api/')) {
      check(relative, 'axios-only-in-core-api', `import axios در «${relative}»`);
    }

    const importedFeature = featureOf(resolved);
    if (
      ownFeature &&
      importedFeature &&
      importedFeature !== ownFeature &&
      !COMPOSITION_FEATURES.has(ownFeature)
    ) {
      check(
        relative,
        'no-cross-feature-import',
        `فیچر «${ownFeature}» از فیچر «${importedFeature}» import کرده است: ${specifier}`,
      );
    }

    if (relative.startsWith('src/shared/') && resolved.startsWith('src/features/')) {
      check(relative, 'shared-must-not-import-features', `import ${specifier}`);
    }

    if (ownFeature && resolved.startsWith('src/app')) {
      check(relative, 'features-must-not-import-app', `import ${specifier}`);
    }

    const isFeatureService = /^src\/features\/[^/]+\/services\//.test(relative);
    if (ownFeature && !isFeatureService && resolved === 'src/core/api/http') {
      check(
        relative,
        'no-direct-http-in-features',
        `فراخوانی مستقیم http.js — از services فیچر استفاده کنید: ${specifier}`,
      );
    }
  }

  if (/\blocalStorage\s*\./.test(source) && relative !== 'src/core/storage.js') {
    check(relative, 'localstorage-only-in-storage', 'استفادهٔ مستقیم از localStorage');
  }
}

if (violations.length === 0) {
  console.log(`✔ مرزهای معماری درست است (${files.length} فایل بررسی شد).`);
  process.exit(0);
}

console.error(`✘ ${violations.length} نقض مرز معماری پیدا شد:\n`);

for (const violation of violations) {
  console.error(`  [${violation.rule}] ${violation.file}`);
  console.error(`      ${violation.detail}\n`);
}

process.exit(1);
