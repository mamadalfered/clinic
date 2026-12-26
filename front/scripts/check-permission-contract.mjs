#!/usr/bin/env node
/*
  بررسی هم‌خوانی کاتالوگ مجوزها و نقش‌های فرانت و بک‌اند.
  --------------------------------------------------------------------------
  چرا این اسکریپت وجود دارد: اگر کلید مجوز یا نقش در فرانت با بک‌اند یکی نباشد،
  هیچ خطای کامپایل/اجرایی رخ نمی‌دهد؛ فقط دکمه یا منو بی‌صدا مخفی می‌ماند
  (یا برچسب نقش خام/لاتین نمایش داده می‌شود).
  منبع حقیقت: PermissionKeys.cs و Roles.cs؛ آینهٔ فرانت: permissions.js و roles.js.
*/

import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');

const BACKEND_FILE = path.resolve(
  ROOT,
  '../backend/1.Core/Clinic.Core/Common/Security/PermissionKeys.cs',
);

const ROLES_BACKEND_FILE = path.resolve(
  ROOT,
  '../backend/1.Core/Clinic.Core/Common/Constants/Roles.cs',
);

const FRONTEND_FILE = path.resolve(ROOT, 'src/core/access/permissions.js');
const FRONTEND_ROLES_FILE = path.resolve(ROOT, 'src/core/access/roles.js');

const KEY_PATTERN = /^[a-z][a-z0-9-]*\.[a-z][a-z0-9-]*$/;

const readText = async (file) => {
  try {
    return await readFile(file, 'utf8');
  } catch {
    console.error(`✘ فایل پیدا نشد: ${file}`);
    process.exit(1);
  }
};

const readJson = async (file) => {
  try {
    return JSON.parse(await readFile(file, 'utf8'));
  } catch {
    console.error(`✘ فایل JSON خوانده نشد: ${file}`);
    process.exit(1);
  }
};

const unique = (values) => [...new Set(values)].sort();

const backendSource = await readText(BACKEND_FILE);
const frontendSource = await readText(FRONTEND_FILE);
const rolesBackendSource = await readText(ROLES_BACKEND_FILE);
const rolesFrontendSource = await readText(FRONTEND_ROLES_FILE);

/* ---------- مجوزها ---------- */

const backendKeys = [
  ...backendSource.matchAll(/public\s+const\s+string\s+\w+\s*=\s*"([^"]+)"/g),
]
  .map((match) => match[1])
  .filter((key) => KEY_PATTERN.test(key));

const frontendKeys = [...frontendSource.matchAll(/:\s*'([^']+)'/g)]
  .map((match) => match[1])
  .filter((key) => KEY_PATTERN.test(key));

const backendSet = new Set(unique(backendKeys));
const frontendSet = new Set(unique(frontendKeys));

const missingInFrontend = [...backendSet].filter((key) => !frontendSet.has(key));
const extraInFrontend = [...frontendSet].filter((key) => !backendSet.has(key));

/* ---------- نقش‌ها ---------- */

/* نگاشت نام ثابت → مقدار ("ServiceProvider" → "sv") و سپس فهرست Roles.All. */
const roleConstants = Object.fromEntries(
  [...rolesBackendSource.matchAll(/public\s+const\s+string\s+(\w+)\s*=\s*"([^"]+)";/g)]
    .map((match) => [match[1], match[2]]),
);

const allBlock = rolesBackendSource.match(/All\s*=\s*new\[\]\s*\{([\s\S]*?)\};/);
const backendRoles = allBlock
  ? allBlock[1]
    .split(',')
    .map((item) => roleConstants[item.trim()])
    .filter(Boolean)
  : [];

const roleKeysBlock = rolesFrontendSource.match(/ROLE_KEYS\s*=\s*Object\.freeze\(\{([\s\S]*?)\}\);/);
const frontendRoles = roleKeysBlock
  ? [...roleKeysBlock[1].matchAll(/(\w+)\s*:\s*'roles\.([\w-]+)'/g)]
    .map((match) => ({ role: match[1], labelKey: match[2] }))
  : [];

const backendRoleSet = new Set(backendRoles);
const frontendRoleSet = new Set(frontendRoles.map((item) => item.role));

const rolesMissingInFrontend = [...backendRoleSet].filter((role) => !frontendRoleSet.has(role));
const rolesExtraInFrontend = [...frontendRoleSet].filter((role) => !backendRoleSet.has(role));

const mislabeledRoles = frontendRoles
  .filter((item) => item.role !== item.labelKey)
  .map((item) => `${item.role} → roles.${item.labelKey}`);

const locales = await Promise.all(
  ['fa', 'en'].map(async (language) => ({
    language,
    common: await readJson(
      path.resolve(ROOT, 'src/core/i18n/locales', language, 'common.json'),
    ),
  })),
);

const labelProblems = [];

for (const { language, common } of locales) {
  const labels = common.roles ?? {};
  const localeRoleKeys = new Set(Object.keys(labels));

  for (const role of backendRoleSet) {
    if (!localeRoleKeys.has(role)) {
      labelProblems.push(`common.${language}: roles.${role} غایب است`);
    } else if (typeof labels[role] !== 'string' || !labels[role].trim()) {
      labelProblems.push(`common.${language}: roles.${role} خالی است`);
    }
  }

  for (const role of localeRoleKeys) {
    if (!backendRoleSet.has(role)) {
      labelProblems.push(`common.${language}: roles.${role} در بک‌اند نیست (کلید کهنه)`);
    }
  }
}

/* ---------- گزارش ---------- */

const problems = [];

if (missingInFrontend.length) {
  problems.push(
    'در فرانت غایب است (بک‌اند دارد):\n'
    + missingInFrontend.map((key) => `    - ${key}`).join('\n'),
  );
}

if (extraInFrontend.length) {
  problems.push(
    'در فرانت اضافه است (بک‌اند ندارد):\n'
    + extraInFrontend.map((key) => `    + ${key}`).join('\n'),
  );
}

if (rolesMissingInFrontend.length) {
  problems.push(
    'نقش در roles.js غایب است (Roles.cs دارد):\n'
    + rolesMissingInFrontend.map((role) => `    - ${role}`).join('\n'),
  );
}

if (rolesExtraInFrontend.length) {
  problems.push(
    'نقش در roles.js اضافه است (Roles.cs ندارد):\n'
    + rolesExtraInFrontend.map((role) => `    + ${role}`).join('\n'),
  );
}

if (mislabeledRoles.length) {
  problems.push(
    'نگاشت برچسب نقش با نام نقش یکی نیست:\n'
    + mislabeledRoles.map((item) => `    - ${item}`).join('\n'),
  );
}

if (labelProblems.length) {
  problems.push(
    'برچسب نقش در کاتالوگ i18n ناقص است:\n'
    + labelProblems.map((item) => `    - ${item}`).join('\n'),
  );
}

if (problems.length) {
  console.error('✘ ناهم‌خوانی کاتالوگ مجوزها/نقش‌ها:\n');
  console.error(problems.join('\n\n'));
  console.error('\n  منبع حقیقت: backend/.../Security/PermissionKeys.cs و Common/Constants/Roles.cs');
  console.error('  آینهٔ فرانت: front/src/core/access/permissions.js و roles.js');
  console.error('  برچسب‌ها: front/src/core/i18n/locales/{fa,en}/common.json → roles.*');
  process.exit(1);
}

console.log(
  `✔ کاتالوگ مجوزها و نقش‌ها و برچسب‌های fa/en هم‌خوان‌اند `
  + `(${backendSet.size} مجوز، ${backendRoleSet.size} نقش).`,
);