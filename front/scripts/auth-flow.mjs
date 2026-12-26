#!/usr/bin/env node
/**
 * auth-flow.mjs — آزمون واقعی جریان ورود با OTP در مرورگر.
 *
 * چرا لازم است: smoke فقط وجود فیلدها را می‌سنجد؛ این تست «ارسال کد →
 * خواندن devCode از صفحه → وارد کردن کد → نشست/ریدایرکت» را می‌آزماید.
 *
 * پیش‌نیاز: `npm run dev` (۵۱۷۳) و API توسعه روی ۷۱۰۰ (پروکسی Vite).
 * اجرا: node scripts/auth-flow.mjs
 */
import { chromium } from 'playwright-core';

const BASE = process.env.SMOKE_BASE_URL || 'http://localhost:5173';
const MOBILE = process.env.AUTH_TEST_MOBILE || '09120000007';

/* از A15 (ورود بین‌المللی) `PhoneInput` مقدار E.164 تولید می‌کند و کشور
   پیش‌فرض را از localStorage ← IP ← locale حدس می‌زند. در مرورگر هدلس هیچ‌کدام
   ایران نیست (معمولاً US)، پس شمارهٔ ملی ۰۹۱۲… در کشور +1 «نامعتبر» می‌شود و
   تست پیش از رسیدن به OTP می‌میرد. کلید واقعی را از `STORAGE_KEYS.phoneCountry`
   (src/config/env.js) و بدون پیشوند از `core/storage.js` کپی کرده‌ایم. */
const COUNTRY_KEY = 'ifarm.phoneCountry';
const countryForMobile = /^\+?989\d{9}$/.test(MOBILE) || /^0?9\d{9}$/.test(MOBILE) ? 'IR' : null;

const browser = await chromium.launch({ channel: 'chrome', headless: true });
const context = await browser.newContext({ viewport: { width: 1280, height: 900 } });

if (countryForMobile) {
  await context.addInitScript(
    ([key, iso]) => window.localStorage.setItem(key, iso),
    [COUNTRY_KEY, countryForMobile],
  );
}

const page = await context.newPage();

const errors = [];
page.on('pageerror', (error) => errors.push(error.message));
page.on('console', (message) => {
  if (message.type() === 'error') errors.push(message.text());
});

try {
  await page.goto(`${BASE}/login`, { waitUntil: 'networkidle' });

  const mobileInput = page.locator('input[type="tel"]').first();
  await mobileInput.waitFor({ state: 'visible', timeout: 15000 });
  await mobileInput.fill(MOBILE);

  await page.getByRole('button', { name: /دریافت کد تأیید/ }).click();

  /* کد فقط وقتی نمایش داده می‌شود که سرور آن را برگرداند (Development/Staging). */
  const devCodeLabel = page.getByText('کد تأیید (حالت تست):');
  await devCodeLabel.waitFor({ state: 'visible', timeout: 20000 });

  const devCode = (await devCodeLabel.locator('span').last().innerText()).trim();

  if (!/^\d{4,8}$/.test(devCode)) {
    throw new Error(`devCode نامعتبر: «${devCode}»`);
  }

  const boxes = page.locator('.otp-input');
  await boxes.first().waitFor({ state: 'visible' });

  const count = await boxes.count();

  if (count !== devCode.length) {
    throw new Error(`تعداد خانه‌های کد (${count}) با طول کد سرور (${devCode.length}) نمی‌خواند.`);
  }

  for (let index = 0; index < count; index += 1) {
    await boxes.nth(index).fill(devCode[index]);
  }

  /* OTP با کامل‌شدن آخرین رقم خودکار ارسال می‌شود؛ دکمه فقط پشتیبان است. */
  const autoSubmitted = await page
    .waitForURL((url) => !url.pathname.startsWith('/login'), { timeout: 8000 })
    .then(() => true)
    .catch(() => false);

  if (!autoSubmitted) {
    await page.getByRole('button', { name: /تأیید و ورود/ }).click();
    await page.waitForURL((url) => !url.pathname.startsWith('/login'), { timeout: 20000 });
  }

  const token = await page.evaluate(() => globalThis.localStorage.getItem('ifarm.accessToken'));

  if (!token) throw new Error('نشست در localStorage ذخیره نشد.');

  if (errors.length > 0) throw new Error(`خطای کنسول: ${errors[0]}`);

  console.log(`✔ ورود OTP کامل شد → ${new URL(page.url()).pathname}`);
} catch (error) {
  console.error(`✘ آزمون ورود شکست خورد: ${error.message}`);
  await page.screenshot({ path: '.preview/auth-flow-failure.png' });

  const alert = await page.locator('[role="alert"]').allInnerTexts().catch(() => []);
  const body = await page.locator('main').innerText().catch(() => '');
  console.error(`  URL: ${page.url()}`);
  console.error(`  alert: ${alert.join(' | ') || '(خالی)'}`);
  console.error(`  متن صفحه: ${body.replaceAll('\n', ' ').slice(0, 300)}`);
  process.exitCode = 1;
} finally {
  await browser.close();
}
