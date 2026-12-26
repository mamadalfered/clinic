#!/usr/bin/env node
/**
 * check-docs.mjs — بررسی سلامت مستندات بدون وابستگی خارجی.
 *
 * چه کاری می‌کند:
 *  ۱) وجود مستندات ضروری را چک می‌کند.
 *  ۲) همهٔ لینک‌های نسبی Markdown را باز می‌کند و وجود مقصد را بررسی می‌کند.
 *  ۳) اگر لینک شکسته/سند ضروری گم‌شده باشد، خروج ۱ می‌دهد.
 *
 * استفاده (از ریشهٔ مخزن): node scripts/check-docs.mjs
 */

import { readdir, readFile, stat } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');

const EXCLUDED_DIRS = new Set([
  '.git', 'node_modules', 'bin', 'obj', 'dist', 'dist-ssr',
  '.preview', '.vs', '.idea', 'coverage', 'TestResults',
  /*
    ⚠️ Knowledge/ دادهٔ مرجع پروتوتایپ است (خروجی export شامل HTML/JS و
    اسنیپت‌های کد)، نه مستند پروژه. پارس کردنش به‌عنوان Markdown لینک‌های
    جعلی می‌سازد (مثلاً regex داخل نمونه‌کد).
  */
  'Knowledge',
]);

const REQUIRED = [
  'README.md',
  'AGENTS.md',
  'docs/README.md',
  'docs/SKILL.md',
  'docs/DOCUMENTATION.md',
  'docs/ARCHITECTURE.md',
  'docs/CONVENTIONS.md',
  'docs/SECURITY.md',
  'docs/skills/SECURITY-SKILL.md',
  'docs/TESTING.md',
  'backend/docs/SKILL.md',
  'backend/docs/ARCHITECTURE.md',
  'backend/docs/API-CONTRACT.md',
  'front/docs/SKILL.md',
  'front/docs/ARCHITECTURE.md',
  'front/docs/ROUTING-ACCESS.md',
  'deploy/nginx.conf',
  'deploy/docker-compose.yml',
  'scripts/new-project.ps1',
];

const failures = [];
let linkCount = 0;
let mdCount = 0;

async function walk(dir) {
  const entries = await readdir(dir, { withFileTypes: true });
  const files = [];

  for (const entry of entries) {
    if (entry.isDirectory()) {
      if (EXCLUDED_DIRS.has(entry.name)) continue;
      files.push(...await walk(path.join(dir, entry.name)));
    } else if (entry.isFile()) {
      files.push(path.join(dir, entry.name));
    }
  }

  return files;
}

function isExternal(target) {
  return /^(https?:|mailto:|tel:|data:|javascript:)/i.test(target)
    || target.startsWith('#');
}

function normalizeTarget(raw) {
  return raw.replace(/^<|>$/g, '').trim();
}

async function exists(target) {
  try {
    await stat(target);
    return true;
  } catch {
    return false;
  }
}

async function checkFile(file) {
  const text = await readFile(file, 'utf8');
  const relativeFile = path.relative(ROOT, file).replaceAll('\\', '/');
  const dir = path.dirname(file);

  // [متن](مقصد) و ![alt](مقصد) — مقصد تا اولین فاصله/پرانتز
  const pattern = /!?\[[^\]]*\]\(([^)\s]+)(?:\s+"[^"]*")?\)/g;

  let match;
  while ((match = pattern.exec(text)) !== null) {
    const target = normalizeTarget(match[1]);
    if (!target || isExternal(target)) continue;

    const withoutAnchor = target.split('#')[0];
    if (!withoutAnchor) continue;

    let decoded;
    try {
      decoded = decodeURIComponent(withoutAnchor);
    } catch {
      decoded = withoutAnchor;
    }

    const absolute = decoded.startsWith('/')
      ? path.join(ROOT, decoded.slice(1))
      : path.resolve(dir, decoded);

    linkCount++;

    if (!(await exists(absolute))) {
      const line = text.slice(0, match.index).split('\n').length;
      failures.push(`لینک شکسته: ${relativeFile}:${line} → ${target}`);
    }
  }
}

const allFiles = await walk(ROOT);
const mdFiles = allFiles.filter((file) => file.endsWith('.md'));
mdCount = mdFiles.length;

for (const required of REQUIRED) {
  if (!(await exists(path.join(ROOT, required)))) {
    failures.push(`سند ضروری وجود ندارد: ${required}`);
  }
}

for (const file of mdFiles) {
  await checkFile(file);
}

if (failures.length > 0) {
  console.error(`✖ ${failures.length} مشکل در مستندات:\n`);
  for (const failure of failures) console.error(` - ${failure}`);
  process.exit(1);
}

console.log(`✔ مستندات سالم است (${mdCount} فایل md، ${linkCount} لینک نسبی، ${REQUIRED.length} سند ضروری).`);
