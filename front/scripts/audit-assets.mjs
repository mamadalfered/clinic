#!/usr/bin/env node
/*
  ممیزی دارایی‌ها و خطاهای کنسول (Asset & console audit)
  --------------------------------------------------------------------------
  همهٔ مسیرهای `scripts/prototype/pages.json` را باز می‌کند و گزارش می‌دهد:
    - درخواست‌های ناموفق (۴۰۴/۵۰۰) — فونت، تصویر، آیکون، چانک
    - خطاهای کنسول و `pageerror`
    - تصاویر بدون `src` یا با `naturalWidth === 0`

  اجرا: npm run audit            (نیازمند npm run dev)
        npm run audit -- "^/admin"
*/

import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { chromium } from 'playwright-core';

const BASE_URL = process.env.AUDIT_BASE_URL || 'http://localhost:5173';
const filter = process.argv[2] ? new RegExp(process.argv[2]) : null;
const pages = JSON.parse(
  await readFile(path.resolve(process.cwd(), 'scripts/prototype/pages.json'), 'utf8'),
).filter((page) => !filter || filter.test(page.route));

const browser = await chromium.launch({ channel: 'chrome', headless: true });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, locale: 'fa-IR' });
const page = await context.newPage();

let failures = 0;
const rows = [];

for (const item of pages) {
  const requests = [];
  const errors = [];
  const onRequestFailed = (request) => requests.push(`${request.failure()?.errorText} ${request.url()}`);
  const onResponse = (response) => {
    if (response.status() >= 400) requests.push(`${response.status()} ${response.url()}`);
  };
  const onConsole = (message) => {
    if (message.type() === 'error') errors.push(message.text().slice(0, 160));
  };
  const onPageError = (error) => errors.push(`pageerror: ${error.message.slice(0, 160)}`);

  page.on('requestfailed', onRequestFailed);
  page.on('response', onResponse);
  page.on('console', onConsole);
  page.on('pageerror', onPageError);

  await page.goto(`${BASE_URL}${item.route}`, { waitUntil: 'networkidle', timeout: 30_000 });
  await page.waitForTimeout(300);
  const images = await page.evaluate(() =>
    [...document.querySelectorAll('img')]
      .filter((img) => !img.getAttribute('src') || img.naturalWidth === 0)
      .map((img) => img.getAttribute('src') || '(no src)'),
  );

  page.off('requestfailed', onRequestFailed);
  page.off('response', onResponse);
  page.off('console', onConsole);
  page.off('pageerror', onPageError);

  const problems = [...requests, ...errors, ...images.map((src) => `img broken ${src}`)];
  if (problems.length > 0) {
    failures += 1;
    rows.push(`${item.route}\n  ${[...new Set(problems)].join('\n  ')}`);
  }
}

await browser.close();
if (rows.length === 0) {
  console.log(`✔ ${pages.length} صفحه بدون خطای دارایی/کنسول`);
} else {
  console.log(rows.join('\n'));
  console.log(`\n✘ ${failures} از ${pages.length} صفحه مشکل دارد`);
  process.exitCode = 1;
}
