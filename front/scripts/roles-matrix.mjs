#!/usr/bin/env node
/**
 * roles-matrix.mjs — ماتریس نقش‌ها در مرورگر واقعی.
 *
 * برای هر نقش (همان کلیدهای `ROLE_HOMES`):
 *   ۱) ورود واقعی: OTP + devCode برای نقش‌های کاربری، ایمیل/رمز برای مدیر.
 *   ۲) ریدایرکت به خانهٔ همان نقش.
 *   ۳) سایدبار: آیتم‌های اختصاصی همان نقش رندر می‌شوند و هیچ لینک پنلِ
 *      نقش دیگری در سایدبار نیست.
 *   ۴) عبور از مرز نقش: باز کردن پنل نقش دیگر → پیام «این پنل برای نقش شما
 *      نیست»؛ برای غیرمدیر، `/admin` → پیام «دسترسی مدیریتی ندارید».
 *
 * پیش‌نیازها:
 *   • فرانت: `npm run dev` روی 5173 (یا SMOKE_BASE_URL).
 *   • API توسعه/استیجینگ با Seed روشن (DemoUsers) روی 7000.
 *   • ⚠️ سقف `auth-strict` پیش‌فرض ۵ درخواست در دقیقه است و ۸ ورود پشت‌سرهم
 *     (۱۶ درخواست OTP) آن را می‌شکند. API را برای این تست با سقف بازتر اجرا
 *     کنید؛ مثلاً در PowerShell:
 *       $env:RateLimiting__AuthEndpoints__PermitLimit=100
 *       dotnet run --project backend/4.EndPoints/Clinic.API
 *     اسکریپت اگر 429 ببیند، همین راهنما را چاپ می‌کند.
 *
 * اجرا: npm run roles:matrix
 * متغیرها:
 *   SMOKE_BASE_URL            پیش‌فرض http://localhost:5173
 *   ROLES_MATRIX_HEADLESS     پیش‌فرض true؛ برای دیدن مرورگر false بدهید.
 *   ROLES_MATRIX_ADMIN_EMAIL / ROLES_MATRIX_ADMIN_PASSWORD
 *                             پیش‌فرض مطابق appsettings.Development.json
 */
import { chromium } from 'playwright-core';
import { mkdir, readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const FRONT_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const BASE = process.env.SMOKE_BASE_URL || 'http://localhost:5173';
const HEADLESS = process.env.ROLES_MATRIX_HEADLESS !== 'false';
const SHOTS = path.join(FRONT_ROOT, '.preview');

/* حساب‌های نمونه — آینهٔ backend/.../Seed/DemoUsers.cs. */
const DEMO_ACCOUNTS = {
  admin: {
    mode: 'password',
    email: process.env.ROLES_MATRIX_ADMIN_EMAIL || 'admin@example.com',
    password: process.env.ROLES_MATRIX_ADMIN_PASSWORD || 'Admin@12345',
  },
  company: { mode: 'otp', mobile: '09120000002' },
  farm: { mode: 'otp', mobile: '09120000003' },
  vet: { mode: 'otp', mobile: '09120000004' },
  consultant: { mode: 'otp', mobile: '09120000005' },
  sv: { mode: 'otp', mobile: '09120000006' },
  jobseeker: { mode: 'otp', mobile: '09120000007' },
  seller: { mode: 'otp', mobile: '09120000014' },
};

const rolesSource = await readFile(path.join(FRONT_ROOT, 'src/core/access/roles.js'), 'utf8');
const roleHomesBlock = rolesSource.match(/export const ROLE_HOMES = Object\.freeze\(\{([\s\S]*?)\}\);/);

if (!roleHomesBlock) {
  console.error('✘ بلوک ROLE_HOMES در src/core/access/roles.js پیدا نشد.');
  process.exit(1);
}

const ROLE_HOMES = Object.fromEntries(
  [...roleHomesBlock[1].matchAll(/(\w+):\s*'([^']+)'/g)].map((match) => [match[1], match[2]]),
);

const { PANEL_SIDEBARS } = await import(
  pathToFileURL(path.join(FRONT_ROOT, 'src/app/navigation/panelSidebars.js')).href
);

const shellCatalog = JSON.parse(
  await readFile(path.join(FRONT_ROOT, 'src/core/i18n/locales/fa/shell.json'), 'utf8'),
);

const ROLE_GUARD_TEXT = shellCatalog.guards.roleTitle;
const ADMIN_GUARD_TEXT = shellCatalog.adminGuard.forbiddenTitle;

const roles = Object.keys(ROLE_HOMES);

const missingAccounts = roles.filter((role) => !DEMO_ACCOUNTS[role]);
if (missingAccounts.length) {
  console.error(`✘ حساب نمونه برای این نقش‌ها تعریف نشده: ${missingAccounts.join(', ')}`);
  process.exit(1);
}

const panelPrefix = (role) => `/${ROLE_HOMES[role].split('/')[1]}`;

const loginWithOtp = async (page, mobile) => {
  await page.goto(`${BASE}/login?lang=fa`, { waitUntil: 'networkidle' });

  const mobileInput = page.locator('input[type="tel"]').first();
  await mobileInput.waitFor({ state: 'visible', timeout: 15000 });
  await mobileInput.fill(mobile);

  await page.getByRole('button', { name: /دریافت کد تأیید/ }).click();

  const devCodeLabel = page.getByText('کد تأیید (حالت تست):');
  await devCodeLabel.waitFor({ state: 'visible', timeout: 20000 });

  const devCode = (await devCodeLabel.locator('span').last().innerText()).trim();

  if (!/^\d{4,8}$/.test(devCode)) {
    throw new Error(`devCode نامعتبر: «${devCode}» (OTP فقط در Development/Staging برمی‌گردد)`);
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

  const autoSubmitted = await page
    .waitForURL((url) => !url.pathname.startsWith('/login'), { timeout: 10000 })
    .then(() => true)
    .catch(() => false);

  if (!autoSubmitted) {
    await page.getByRole('button', { name: /تأیید و ورود/ }).click();
  }
};

const loginWithPassword = async (page, email, password) => {
  await page.goto(`${BASE}/admin-login?lang=fa`, { waitUntil: 'networkidle' });

  await page.locator('input[type="email"]').fill(email);
  await page.locator('input[type="password"]').fill(password);
  await page.getByRole('button', { name: /ورود به پنل مدیریت/ }).click();
};

const assertHome = async (page, role) => {
  const home = ROLE_HOMES[role];

  await page.waitForURL((url) => url.pathname === home, { timeout: 25000 });

  /* ⚠️ URL پیش از تعویض پوسته عوض می‌شود؛ تا وقتی سایدبارِ پنل جای سایدبارِ
     صفحهٔ ورود را نگرفته، خواندن hrefها می‌تواند منوی مهمان را ببیند. پس اول
     یک آیتم اختصاصی همین پنل را می‌بندیم. */
  const owned = (PANEL_SIDEBARS[role] ?? [])
    .flatMap((group) => group.items.map((item) => item.href))
    .filter((href) => href.startsWith(`${panelPrefix(role)}/`) || href === panelPrefix(role));

  const anchor = owned.find((href) => href !== home) ?? home;

  await page
    .locator(`aside a[href="${anchor}"]`)
    .waitFor({ state: 'visible', timeout: 15000 });

  const hrefs = await page
    .locator('aside a')
    .evaluateAll((links) => links.map((link) => link.getAttribute('href')));

  if (!hrefs.includes(home)) {
    throw new Error(`سایدبار لینک خانهٔ نقش (${home}) را ندارد.`);
  }

  const missingOwned = owned.filter((href) => !hrefs.includes(href));

  if (missingOwned.length) {
    throw new Error(`آیتم‌های پنل ${role} در سایدبار غایب‌اند: ${missingOwned.join(', ')}`);
  }

  const foreignPrefixes = roles
    .filter((other) => other !== role)
    .map(panelPrefix)
    .filter((prefix) => hrefs.some((href) => href === prefix || href.startsWith(`${prefix}/`)));

  if (foreignPrefixes.length) {
    throw new Error(`سایدبار ${role} لینک پنل نقش دیگر دارد: ${foreignPrefixes.join(', ')}`);
  }
};

const assertCrossRoleBlocked = async (page, role) => {
  const otherRole = roles[(roles.indexOf(role) + 1) % roles.length];
  const otherIsAdmin = otherRole === 'admin';

  await page.goto(`${BASE}${ROLE_HOMES[otherRole]}?lang=fa`, { waitUntil: 'networkidle' });
  await page
    .getByText(otherIsAdmin ? ADMIN_GUARD_TEXT : ROLE_GUARD_TEXT)
    .waitFor({ state: 'visible', timeout: 15000 });

  if (role !== 'admin' && !otherIsAdmin) {
    await page.goto(`${BASE}/admin?lang=fa`, { waitUntil: 'networkidle' });
    await page.getByText(ADMIN_GUARD_TEXT).waitFor({ state: 'visible', timeout: 15000 });
  }
};

await mkdir(SHOTS, { recursive: true });

const browser = await chromium.launch({ channel: 'chrome', headless: HEADLESS });
const results = [];

for (const role of roles) {
  const account = DEMO_ACCOUNTS[role];
  const context = await browser.newContext({ viewport: { width: 1280, height: 900 } });
  const page = await context.newPage();

  const pageErrors = [];
  const rateLimited = [];
  const serverErrors = [];

  page.on('pageerror', (error) => pageErrors.push(error.message));
  page.on('response', (response) => {
    if (response.status() === 429) rateLimited.push(response.url());
    if (response.status() >= 500) serverErrors.push(`${response.status()} ${response.url()}`);
  });

  await context.addInitScript(() => {
    localStorage.setItem('ifarm.language', 'fa');
    /* مرورگر تست locale=en-US است؛ بدون این، حدس کشور ورودی موبایل US می‌شود
       و شمارهٔ ۰۹… ایرانی «نامعتبر» می‌ماند. */
    localStorage.setItem('ifarm.phoneCountry', 'IR');
  });

  try {
    if (account.mode === 'password') {
      await loginWithPassword(page, account.email, account.password);
    } else {
      await loginWithOtp(page, account.mobile);
    }

    await assertHome(page, role);
    await assertCrossRoleBlocked(page, role);

    if (pageErrors.length) {
      throw new Error(`خطای صفحه: ${pageErrors[0]}`);
    }

    if (serverErrors.length) {
      throw new Error(`پاسخ ۵xx از API: ${serverErrors[0]}`);
    }

    console.log(`✔ ${role} → ${ROLE_HOMES[role]} (سایدبار و مرز نقش سالم)`);
    results.push({ role, ok: true });
  } catch (error) {
    const hint = rateLimited.length
      ? '\n  ⚠️ پاسخ 429: سقف auth-strict پر شده. API را با ' +
        'RateLimiting__AuthEndpoints__PermitLimit=100 اجرا کنید.'
      : '';

    console.error(`✘ ${role}: ${error.message}${hint}`);
    console.error(`  URL: ${page.url()}`);

    const shot = path.join(SHOTS, `roles-matrix-${role}.png`);
    await page.screenshot({ path: shot }).catch(() => {});
    console.error(`  اسکرین‌شات: ${path.relative(FRONT_ROOT, shot)}`);

    results.push({ role, ok: false });
  } finally {
    await context.close();
  }
}

await browser.close();

const failed = results.filter((result) => !result.ok);

if (failed.length) {
  console.error(`\n✘ ماتریس نقش‌ها: ${failed.length} از ${results.length} نقش شکست خورد.`);
  process.exit(1);
}

console.log(`\n✔ ماتریس نقش‌ها سالم است (${results.length} نقش).`);