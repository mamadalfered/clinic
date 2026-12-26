#!/usr/bin/env node
/**
 * E2E قرارداد API — «آیا فرانت با بک‌اند زنده حرف می‌زند؟»
 *
 * هدف: قبل از تست مرورگری، مطمئن شویم قراردادهای کلیدی (ورود، دیکشنری،
 * کاتالوگ، محتوا، کاریابی، پلن‌ها و پنل مدیریت) با پاسخ ۲۰۰ و شکل دادهٔ
 * انتظاری برمی‌گردند.
 *
 * اجرا:
 *   npm run e2e:api
 *   $env:E2E_API_BASE='http://127.0.0.1:7100'; npm run e2e:api
 *
 * پیش‌نیاز: API در حالت Development بالا باشد (devCode/OTP و Seed).
 *
 * ⚠️ این تست چیزی نمی‌نویسد (به‌جز ورود) تا دیتابیس توسعه آلوده نشود.
 */
import process from 'node:process';

const BASE = (process.env.E2E_API_BASE || 'http://127.0.0.1:7100').replace(/\/$/, '');
const ADMIN_EMAIL = process.env.E2E_ADMIN_EMAIL || 'admin@example.com';
const ADMIN_PASSWORD = process.env.E2E_ADMIN_PASSWORD || 'Admin@12345';

let passed = 0;
const failures = [];

const check = (name, condition, detail = '') => {
  if (condition) {
    passed += 1;
    console.log(`  ✔ ${name}`);
    return;
  }

  failures.push(`${name}${detail ? ` — ${detail}` : ''}`);
  console.error(`  ✘ ${name}${detail ? ` — ${detail}` : ''}`);
};

const request = async (path, { method = 'GET', token, body } = {}) => {
  const response = await fetch(`${BASE}${path}`, {
    method,
    headers: {
      Accept: 'application/json',
      ...(body ? { 'Content-Type': 'application/json' } : {}),
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: body ? JSON.stringify(body) : undefined,
  });

  const text = await response.text();
  let json = null;

  try {
    json = text ? JSON.parse(text) : null;
  } catch {
    json = null;
  }

  return { status: response.status, json, text };
};

const main = async () => {
  console.log(`\nE2E API → ${BASE}\n`);

  /* ۱) ورود ادمین (تنها نوشتنِ تست). */
  const login = await request('/api/auth/login', {
    method: 'POST',
    body: { email: ADMIN_EMAIL, password: ADMIN_PASSWORD },
  });

  check('POST /api/auth/login → 200', login.status === 200, `status=${login.status}`);
  const token = login.json?.data?.accessToken;
  check('پاسخ ورود شامل accessToken و user', Boolean(token && login.json?.data?.user?.id));

  if (!token) {
    console.error('\n✘ بدون توکن ادامه ممکن نیست.\n');
    process.exit(1);
  }

  const endpoints = [
    ['GET /api/auth/me', '/api/auth/me', (data) => Array.isArray(data?.roles)],
    ['GET /api/auth/roles (عمومی)', '/api/auth/roles', (data) => data?.length >= 5],
    ['GET /api/home', '/api/home', (data) => data && typeof data === 'object'],
    ['GET /api/companies', '/api/companies?pageSize=5', (data) => Array.isArray(data?.items)],
    ['GET /api/farms/directory', '/api/farms/directory?pageSize=5', (data) => 'totalCount' in (data ?? {})],
    ['GET /api/products', '/api/products?pageSize=5', (data) => Array.isArray(data?.items)],
    ['GET /api/providers', '/api/providers?pageSize=5', (data) => Array.isArray(data?.items) && 'totalCount' in (data ?? {})],
    ['GET /api/checklists', '/api/checklists?pageSize=5', (data) => Array.isArray(data?.items)],
    ['GET /api/expos', '/api/expos?page=1&pageSize=5', (data) => Array.isArray(data?.items)],
    ['GET /api/jobs', '/api/jobs?pageSize=5', (data) => Array.isArray(data?.items)],
    ['GET /api/plans', '/api/plans', (data) => Array.isArray(data)],
    ['GET /api/provinces', '/api/provinces', (data) => Array.isArray(data)],
    ['GET /api/categories?kind=product', '/api/categories?kind=product', (data) => Array.isArray(data)],
    ['GET /api/pages (لیست صفحات)', '/api/pages', (data) => Array.isArray(data) && data.length > 0],
    ['GET /api/pages/terms (عمومی)', '/api/pages/terms', (data) => data?.slug === 'terms' && Boolean(data?.body)],
    ['GET /api/faqs (عمومی)', '/api/faqs', (data) => Array.isArray(data) && data.length >= 5],
    ['GET /api/articles', '/api/articles?pageSize=5', (data) => Array.isArray(data?.items) && 'totalCount' in (data ?? {})],
    ['GET /api/videos', '/api/videos?pageSize=5', (data) => Array.isArray(data?.items) && 'totalCount' in (data ?? {})],
    ['GET /api/courses', '/api/courses?pageSize=5', (data) => Array.isArray(data?.items) && 'totalCount' in (data ?? {})],
    ['GET /api/stories (عمومی)', '/api/stories', (data) => Array.isArray(data)],
    ['GET /api/reviews/summary (عمومی)', '/api/reviews/summary?targetType=provider&targetId=00000000-0000-0000-0000-000000000001', (data) => data && 'average' in data && Boolean(data?.distribution)],
    ['GET /api/admin/dashboard', '/api/admin/dashboard', (data) => 'counters' in (data ?? {})],
    /* خلاصه‌های سرصفحه (عمومی) — عدد باید از DB بیاید، نه ثابت فرانت. */
    ['GET /api/stats (عمومی)', '/api/stats', (data) => typeof data?.users === 'number' && typeof data?.articles === 'number'],
    ['GET /api/ads/summary', '/api/ads/summary', (data) => typeof data?.total === 'number' && Array.isArray(data?.byCategory)],
    ['GET /api/jobs/summary', '/api/jobs/summary', (data) => typeof data?.published === 'number' && Array.isArray(data?.byEmploymentType)],
    ['GET /api/providers/summary', '/api/providers/summary', (data) => typeof data?.total === 'number' && Array.isArray(data?.byKind)],
    /* فهرست‌های مدیریتی/پنل — پیش‌تر در فرانت دادهٔ ثابت داشتند. */
    ['GET /api/complaints (مدیر)', '/api/complaints?pageSize=5', (data) => Array.isArray(data?.items) && 'totalCount' in (data ?? {})],
    ['GET /api/livestock (مدیر)', '/api/livestock?pageSize=5', (data) => Array.isArray(data?.items) && 'totalCount' in (data ?? {})],
    ['GET /api/billing/invoices (مدیر)', '/api/billing/invoices?pageSize=5', (data) => Array.isArray(data?.items) && 'totalCount' in (data ?? {})],
    ['GET /api/billing/orders/mine', '/api/billing/orders/mine', (data) => Array.isArray(data?.items) || Array.isArray(data)],
    /* موج A7 (پروتوتایپ html2): فیلتر صنعت شرکت، پرچم/ویژهٔ محصول، دستهٔ کارجو. */
    ['GET /api/companies?industry=tajhiz', '/api/companies?industry=tajhiz&pageSize=5', (data) => Array.isArray(data?.items) && data.items.every((item) => item.industry === 'tajhiz')],
    ['GET /api/products?flag=new', '/api/products?flag=new&pageSize=5', (data) => Array.isArray(data?.items) && data.items.every((item) => item.isNew === true)],
    ['GET /api/products?featured=true', '/api/products?featured=true&pageSize=10', (data) => Array.isArray(data?.items) && data.items.every((item) => item.isFeatured === true)],
    ['GET /api/jobseekers?category=vet', '/api/jobseekers?category=vet&pageSize=5', (data) => Array.isArray(data?.items) && data.items.every((item) => item.category === 'vet')],
    ['GET /api/jobseekers/summary', '/api/jobseekers/summary', (data) => typeof data?.total === 'number' && Array.isArray(data?.byCategory) && typeof data?.openToWork === 'number'],
  ];

  for (const [name, path, asserts] of endpoints) {
    const result = await request(path, { token });
    check(`${name} → 200`, result.status === 200, `status=${result.status}`);

    if (result.status === 200) {
      check(`  شکل دادهٔ ${name}`, asserts(result.json?.data), JSON.stringify(result.json?.data)?.slice(0, 80));
    }
  }

  /* ۲) مسیر محافظت‌شده بدون توکن باید ۴۰۱ بدهد. */
  const anonymous = await request('/api/admin/dashboard');
  check('GET /api/admin/dashboard بدون توکن → 401', anonymous.status === 401, `status=${anonymous.status}`);

  /* ۳) مسیر عمومی ناموجود باید ۴۰۴ بدهد (نه ۵۰۰). */
  const missing = await request('/api/definitely-not-a-route');
  check('مسیر ناشناخته → 404', missing.status === 404, `status=${missing.status}`);

  console.log(`\n${failures.length === 0 ? '✔' : '✘'} E2E API: ${passed} بررسی موفق، ${failures.length} ناموفق\n`);

  if (failures.length > 0) {
    failures.forEach((failure) => console.error(`  - ${failure}`));
    process.exit(1);
  }
};

main().catch((error) => {
  console.error(`✘ خطای اجرای E2E: ${error.message}`);
  console.error(`  آیا API روی ${BASE} بالاست؟`);
  process.exit(2);
});
