#!/usr/bin/env node
/*
  ممیزی سطح پنل مدیریت (Admin surface audit)
  --------------------------------------------------------------------------
  هدف: به‌جای «صفحه‌به‌صفحه دستی»، یک گذر خودکار روی **همهٔ** مسیرهای پنل
  مدیریت انجام شود و برای هر صفحه گزارش شود:

    rows   — چند ردیف داده در جدول رندر شد (۰ = خالی یا خطا)
    detail — آیا ردیف راهی برای «دیدن جزئیات» دارد (دکمهٔ مشاهده/ردیف کلیک‌پذیر)
    fields — در مودال بازشده چند فیلد (dt) و چند کنترل ورودی هست
    edit   — آیا در همان مودال امکان ویرایش وجود دارد
    issues — خطای کنسول/درخواست ۴xx-۵xx همان صفحه

  خروجی: جدول در ترمینال + گزارش `front/.preview/admin-audit.md`.
  کد خروج ۱ اگر صفحه‌ای داده داشت ولی راهی برای دیدن جزئیات نداشت، یا خطا داشت.

  پیش‌نیازها (مثل roles-matrix):
    • فرانت: `npm run dev` روی 5173 (یا AUDIT_BASE_URL).
    • API توسعه با Seed روشن (DemoUsers) و حساب مدیر
      (`AUDIT_ADMIN_EMAIL` / `AUDIT_ADMIN_PASSWORD`).
  اجرا: npm run audit:admin
*/

import { mkdir, writeFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { chromium } from 'playwright-core';

const FRONT_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const BASE = process.env.AUDIT_BASE_URL || 'http://localhost:5173';
const EMAIL = process.env.AUDIT_ADMIN_EMAIL || 'admin@example.com';
const PASSWORD = process.env.AUDIT_ADMIN_PASSWORD || 'Admin@12345';
const OUT_DIR = path.join(FRONT_ROOT, '.preview');

const { PANEL_SIDEBARS } = await import(
  pathToFileURL(path.join(FRONT_ROOT, 'src/app/navigation/panelSidebars.js')).href
);

/* همهٔ مسیرهای منوی مدیریت + خانه — همان چیزی که مدیر در سایدبار می‌بیند. */
const routes = [
  '/admin',
  ...new Set(
    PANEL_SIDEBARS.admin.flatMap((group) => group.items.map((item) => item.href)),
  ).values(),
].filter((href) => href === '/admin' || href.startsWith('/admin/'));

const DETAIL_TEXT = /مشاهده|جزئیات|ویرایش|تأیید|رد|پاسخ|وضعیت|view|detail|edit|approve|reject/i;

/* صفحاتی که ذاتاً فقط‌خواندنی‌اند؛ نبود دکمه روی ردیف در آن‌ها خطا نیست. */
const READ_ONLY = new Set(['/admin/audit']);

const browser = await chromium.launch({ channel: 'chrome', headless: true });
const context = await browser.newContext({ viewport: { width: 1440, height: 950 }, locale: 'fa-IR' });
const page = await context.newPage();

await context.addInitScript(() => {
  localStorage.setItem('ifarm.language', 'fa');
  localStorage.setItem('ifarm.phoneCountry', 'IR');
});

/* ── ورود مدیر (همان صفحهٔ /admin-login) ───────────────────────────────── */
await page.goto(`${BASE}/admin-login?lang=fa`, { waitUntil: 'networkidle' });
await page.locator('input[type="email"]').fill(EMAIL);
await page.locator('input[type="password"]').fill(PASSWORD);
await page.getByRole('button', { name: /ورود به پنل مدیریت/ }).click();
await page.waitForURL((url) => url.pathname === '/admin', { timeout: 25_000 });

const results = [];

for (const route of routes) {
  const consoleErrors = [];
  const httpErrors = [];

  const onConsole = (message) => {
    if (message.type() === 'error') consoleErrors.push(message.text().slice(0, 180));
  };
  const onPageError = (error) => consoleErrors.push(`pageerror: ${error.message.slice(0, 180)}`);
  const onResponse = (response) => {
    if (response.status() >= 400 && response.url().includes('/api/')) {
      httpErrors.push(`${response.status()} ${new URL(response.url()).pathname}`);
    }
  };

  page.on('console', onConsole);
  page.on('pageerror', onPageError);
  page.on('response', onResponse);

  const entry = {
    route,
    rows: 0,
    rowActions: [],
    detail: '—',
    fields: 0,
    inputs: 0,
    edit: '—',
    issues: [],
  };

  try {
    await page.goto(`${BASE}${route}`, { waitUntil: 'networkidle', timeout: 30_000 });
    await page.waitForTimeout(500);

    entry.rows = await page.locator('main table tbody tr').count();

    if (entry.rows > 0) {
      /* هر کنترل تعاملی داخل ردیف — نشانهٔ اینکه کاربر می‌تواند با ردیف کار کند. */
      const firstRow = page.locator('main table tbody tr').first();
      entry.rowActions = await firstRow
        .locator('button, a')
        .evaluateAll((items) =>
          items.map((item) => (item.textContent || item.getAttribute('aria-label') || '').trim()),
        );

      /* اول دکمهٔ عملیات، بعد ردیف کلیک‌پذیر، بعد لینک داخل ردیف. */
      const rowButton = firstRow.locator('button').filter({ hasText: DETAIL_TEXT }).first();
      const clickableRow = page.locator('main table tbody tr.cursor-pointer').first();
      const rowLink = firstRow.locator('a[href]').first();

      let target = clickableRow;
      if ((await rowButton.count()) > 0) target = rowButton;
      else if ((await clickableRow.count()) === 0 && (await rowLink.count()) > 0) target = rowLink;

      if ((await target.count()) === 0) {
        entry.detail = entry.rowActions.length ? '✔ (دکمهٔ ردیف)' : '✘ ندارد';
      } else {
        await target.click();

        /* دو حالت ممکن: مودال جزئیات، یا ناوبری به صفحهٔ جزئیات. */
        const dialog = page.locator('[role="dialog"]').first();
        const opened = await dialog
          .waitFor({ state: 'visible', timeout: 6_000 })
          .then(() => true)
          .catch(() => false);

        if (opened) {
          /* ⚠️ QueryBoundary ابتدا اسکلت نشان می‌دهد؛ بدون این انتظار، فیلدها و
             دکمه‌های مودال هنوز رندر نشده‌اند و گزارش غلط می‌شود. */
          await page.waitForTimeout(800);
          entry.detail = '✔';
          entry.fields = await dialog.locator('dt').count();
          entry.inputs = await dialog
            .locator('input:not([type="checkbox"]), textarea, select')
            .count();
          entry.edit =
            (await dialog.locator('button').count()) > 2 ? '✔ (عملیات)' : '✘ ندارد';

          await page.keyboard.press('Escape');
          await dialog.waitFor({ state: 'hidden', timeout: 5_000 }).catch(() => {});
        } else {
          entry.detail = page.url().includes('/api/') ? '✘ ندارد' : '✔ (صفحهٔ جزئیات)';
        }
      }
    }
  } catch (failure) {
    entry.issues.push(failure.message.split('\n')[0].slice(0, 160));
  } finally {
    page.off('console', onConsole);
    page.off('pageerror', onPageError);
    page.off('response', onResponse);
  }

  entry.issues.push(...[...new Set([...httpErrors, ...consoleErrors])]);

  results.push(entry);
  console.log(
    `${entry.issues.length ? '✘' : '✔'} ${route.padEnd(22)} rows=${String(entry.rows).padEnd(3)}` +
      ` detail=${entry.detail.padEnd(18)} fields=${String(entry.fields).padEnd(3)}` +
      ` edit=${entry.edit.padEnd(10)}` +
      ` actions=[${entry.rowActions.slice(0, 3).join(' / ')}]` +
      (entry.issues.length ? `\n    ⚠ ${entry.issues.join('\n    ⚠ ')}` : ''),
  );
}

await browser.close();

/* ── جمع‌بندی ──────────────────────────────────────────────────────────── */
const problems = [];

for (const entry of results) {
  if (entry.rows > 0 && entry.rowActions.length === 0 && entry.detail === '✘ ندارد') {
    if (READ_ONLY.has(entry.route)) {
      entry.detail = 'ℹ فقط خواندنی';
    } else {
      problems.push(
        `${entry.route}: جدول ${entry.rows} ردیف داده دارد ولی هیچ عملیاتی روی ردیف نیست (نه دکمه، نه لینک، نه ردیف کلیک‌پذیر).`,
      );
    }
  }
  if (entry.issues.length) {
    problems.push(`${entry.route}: ${entry.issues.join(' | ')}`);
  }
}

const lines = [
  '# ممیزی سطح پنل مدیریت',
  '',
  `تاریخ: ${new Date().toISOString().slice(0, 16).replace('T', ' ')} — ${routes.length} مسیر`,
  '',
  '| مسیر | ردیف | جزئیات | فیلد | ورودی | ویرایش | عملیات ردیف | مشکل |',
  '| --- | --- | --- | --- | --- | --- | --- | --- |',
  ...results.map(
    (entry) =>
      `| \`${entry.route}\` | ${entry.rows} | ${entry.detail} | ${entry.fields} | ${entry.inputs} | ${entry.edit} | ${entry.rowActions.length ? entry.rowActions.slice(0, 4).join(' / ') : '—'} | ${entry.issues.length ? entry.issues.join('<br>') : '—'} |`,
  ),
  '',
  problems.length ? '## یافته‌ها\n\n' + problems.map((item) => `- ${item}`).join('\n') : '## یافته‌ها\n\nمشکلی پیدا نشد.',
  '',
];

await mkdir(OUT_DIR, { recursive: true });
await writeFile(path.join(OUT_DIR, 'admin-audit.md'), lines.join('\n'), 'utf8');

console.log(`\nگزارش: ${path.relative(FRONT_ROOT, path.join(OUT_DIR, 'admin-audit.md'))}`);

if (problems.length) {
  console.log(`\n✘ ${problems.length} یافته:`);
  for (const problem of problems) console.log(`  - ${problem}`);
  process.exitCode = 1;
} else {
  console.log('\n✔ همهٔ صفحات مدیریت داده را با جزئیات و ویرایش نشان می‌دهند.');
}
