#!/usr/bin/env node
/*
  دود-تست مرورگری (Smoke) — پوسته‌ها، ناوبری، ورود و ۴۰۴.
  --------------------------------------------------------------------------
  پیش‌نیاز: `npm run dev` بالا باشد (بک‌اند لازم نیست؛ این فاز فقط UI است).
  اجرا: npm run smoke
  ⚠️ جای تست واحد را نمی‌گیرد؛ هدفش اطمینان از سالم‌بودن پوسته‌ها و مسیرهای
     کلیدی پس از هر تغییر زیرساختی است.
  ⚠️ مهمان (بدون نشست) ریشه را به خبرینو می‌رود و فقط سایدبار عمومی را
     می‌بیند؛ پنل‌ها/مدیریت با گارد به ورود یا پیام دسترسی هدایت می‌شوند.
*/

import assert from 'node:assert/strict';
import { mkdir } from 'node:fs/promises';
import path from 'node:path';
import { chromium } from 'playwright-core';

const BASE_URL = process.env.SMOKE_BASE_URL || 'http://localhost:5173';
const ARTIFACTS = path.resolve(process.cwd(), '.preview');
const step = (message) => console.log(`  → ${message}`);
const shot = (page, name) => page.screenshot({ path: path.join(ARTIFACTS, name), fullPage: false });

await mkdir(ARTIFACTS, { recursive: true });

const browser = await chromium.launch({ channel: 'chrome', headless: true });
const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, locale: 'fa-IR' });
const page = await context.newPage();

const pageErrors = [];
page.on('pageerror', (error) => pageErrors.push(error.message));

const goto = async (route) => {
  await page.goto(`${BASE_URL}${route}`, { waitUntil: 'networkidle' });
  await page.waitForTimeout(400);
};

try {
  step('مهمان — ریشه به خبرینو می‌رود و سایدبار عمومی را می‌بیند');
  await goto('/');
  await page.waitForURL(`${BASE_URL}/news`, { timeout: 15_000 });
  await page.locator('header').waitFor();
  assert.ok((await page.locator('aside a').count()) >= 10, 'سایدبار عمومی آیتم کافی ندارد');
  assert.ok((await page.locator('main *').count()) >= 50, 'محتوای صفحهٔ فرود خالی است');
  await shot(page, '01-home.png');

  step('ناوبری سایدبار به «شرکت‌ها»');
  await page.locator('aside a[href="/companies"]').first().click();
  await page.waitForURL(`${BASE_URL}/companies`, { timeout: 15_000 });
  await page.locator('main').waitFor();
  await shot(page, '02-companies.png');

  step('ورود — صفحهٔ موبایل‌اوت‌پی');
  await goto('/login');
  await page.locator('main input[type="tel"]').first().waitFor();
  await shot(page, '03-login.png');

  step('گارد پنل نقش — مهمان به ورود می‌رود');
  await goto('/farm/dashboard');
  await page.waitForURL(`${BASE_URL}/login`, { timeout: 15_000 });

  step('گارد پنل مدیریت — مهمان پیام ورود می‌بیند و سایدبار ادمین ندارد');
  await goto('/admin');
  await page.getByText('برای دیدن پنل مدیریت وارد شوید').first().waitFor();
  assert.equal(await page.locator('aside a').count(), 0, 'سایدبار ادمین نباید برای مهمان رندر شود');
  await shot(page, '05-admin-guard.png');

  step('موبایل ۳۹۰px — نوبار شناور پایین، بدون کشو');
  await page.setViewportSize({ width: 390, height: 844 });
  await goto('/news');
  const bottomNav = page.locator('nav.ifarm-bn').first();
  await bottomNav.waitFor();
  assert.equal(await page.locator('aside').first().isVisible(), false, 'سایدبار در موبایل نباید دیده شود');
  await shot(page, '06-mobile-news.png');
  await page.setViewportSize({ width: 1440, height: 900 });

  step('مسیر ناشناخته → ۴۰۴');
  await goto('/this-page-does-not-exist');
  await page.getByRole('heading', { name: /یافت نشد/ }).waitFor();
  await shot(page, '07-404.png');

  assert.deepEqual(pageErrors, [], `خطای مرورگر: ${pageErrors.join(' | ')}`);

  console.log('\n✔ دود-تست مرورگری با موفقیت انجام شد. تصاویر در front/.preview');
  process.exitCode = 0;
} catch (error) {
  console.error('\n✘ دود-تست شکست خورد:', error?.message ?? error);
  await page.screenshot({ path: path.join(ARTIFACTS, 'failure.png'), fullPage: false }).catch(() => {});
  process.exitCode = 1;
} finally {
  await browser.close();
}
