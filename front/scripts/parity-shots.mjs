#!/usr/bin/env node
/*
  اسکرین‌شات تطبیقی با پروتوتایپ (Visual parity)
  --------------------------------------------------------------------------
  برای هر صفحه، هم نسخهٔ اپ و هم نسخهٔ HTML پروتوتایپ را در ۱۴۴۰px تمام‌صفحه
  عکس می‌گیرد تا کنار هم مقایسه شوند (ابزار مقایسهٔ تصویری، مرحلهٔ بعد).

  پیش‌نیاز: `npm run dev` بالا باشد + Chrome نصب‌شده.
  اجرا:
    npm run parity                    همهٔ صفحه‌ها
    npm run parity -- "^/admin"      فیلتر مسیر با regex

  خروجی: `front/.preview/parity/{app,proto}__<slug>.png`
  عرض: پیش‌فرض ۱۴۴۰؛ برای موبایل `PARITY_WIDTH=390 npm run parity -- <regex>`
  ⚠️ صفحه‌های پویا (کاروسل/استوری) را دوبار با فاصله بگیر؛ اختلاف لحظه‌ای
     می‌تواند گمراه‌کننده باشد.
*/

import { existsSync } from 'node:fs';
import { mkdir, readFile } from 'node:fs/promises';
import path from 'node:path';
import { chromium } from 'playwright-core';

const BASE_URL = process.env.PARITY_BASE_URL || 'http://localhost:5173';
const API_URL = process.env.PARITY_API_URL || 'http://127.0.0.1:7100';

/* پروتوتایپ داخل همین مخزن است (`Knowledge/html2`). پیش‌فرض قبلی مسیر مطلقِ
   ماشین سازنده بود (`K:/Animal-husbandry/…`) و روی هر ماشین دیگری بی‌صدا
   شکست می‌خورد: همهٔ عکس‌های proto با ERR_FILE_NOT_FOUND می‌رفتند ولی ابزار
   همچنان «سبز» خروج می‌داد. حالا از کنار این فایل به ریشه می‌رویم:
   front/scripts → front → مخزن. */
const PROTO_DIR = process.env.PARITY_PROTO_DIR
  || path.resolve(import.meta.dirname, '..', '..', 'Knowledge', 'html2');
const WIDTH = Number(process.env.PARITY_WIDTH || 1440);
const HEIGHT = Number(process.env.PARITY_HEIGHT || 900);
const OUT = path.resolve(process.cwd(), WIDTH === 1440 ? '.preview/parity' : `.preview/parity-${WIDTH}`);
const manifestPath = path.resolve(process.cwd(), 'scripts/prototype/pages.json');

const filter = process.argv[2] ? new RegExp(process.argv[2]) : null;
const pages = JSON.parse(await readFile(manifestPath, 'utf8')).filter(
  (page) => !filter || filter.test(page.route),
);

if (pages.length === 0) {
  console.error('هیچ صفحه‌ای با فیلتر پیدا نشد.');
  process.exit(1);
}

/**
 * مسیرهای پویا در `pages.json` شناسهٔ نمونهٔ پروتوتایپ دارند (`/company/1`).
 * چون صفحه‌های اپ داده‌محورند، همان شناسه در دیتابیس وجود ندارد و صفحه
 * «پیدا نشد» عکس می‌گیرد. این‌جا شناسهٔ واقعی از API خوانده و جایگزین می‌شود؛
 * اگر API بالا نباشد، مسیر اصلی دست‌نخورده می‌ماند.
 */
const DYNAMIC_ROUTES = {
  '/company/1': async () => {
    const page = await fetchJson('/companies?page=1&pageSize=1');
    return page?.items?.[0]?.slug;
  },
  '/livestock/1': async () => {
    const page = await fetchJson('/farms/directory?page=1&pageSize=1');
    return page?.items?.[0]?.id;
  },
  '/product/1': async () => {
    const page = await fetchJson('/products?page=1&pageSize=1');
    return page?.items?.[0]?.slug;
  },
  '/ads/1': async () => {
    const page = await fetchJson('/ads?page=1&pageSize=1');
    return page?.items?.[0]?.id;
  },
  '/service/1': async () => {
    const page = await fetchJson('/providers?page=1&pageSize=1');
    return page?.items?.[0]?.id;
  },
};

const fetchJson = async (endpoint) => {
  try {
    const response = await fetch(`${API_URL}/api${endpoint}`, {
      headers: { Accept: 'application/json' },
      signal: AbortSignal.timeout(5000),
    });

    if (!response.ok) return null;

    const body = await response.json();
    return body?.data ?? null;
  } catch {
    return null;
  }
};

const resolvedRoutes = new Map();
for (const [route, resolve] of Object.entries(DYNAMIC_ROUTES)) {
  if (!pages.some((page) => page.route === route)) continue;

  const id = await resolve();

  if (id) {
    resolvedRoutes.set(route, route.replace(/\/1$/, `/${id}`));
    console.log(`↻ ${route} → ${resolvedRoutes.get(route)}`);
  } else {
    console.log(`⚠ شناسهٔ واقعی برای ${route} پیدا نشد؛ مسیر نمونه عکس گرفته می‌شود.`);
  }
}

if (pages.some((page) => DYNAMIC_ROUTES[page.route])) {
  const unresolved = pages.filter(
    (page) => DYNAMIC_ROUTES[page.route] && !resolvedRoutes.has(page.route),
  );

  if (unresolved.length > 0) {
    console.warn(
      `⚠ ${unresolved.length} مسیر پویا با شناسهٔ نمونه عکس می‌گیرد (API بالا نیست؟).`,
    );
  }
}

/* بی‌صدا «سبز» نشو: بدون پروتوتایپ، عدد parity معنا ندارد. */
if (!existsSync(PROTO_DIR)) {
  console.error(`✘ پوشهٔ پروتوتایپ پیدا نشد: ${PROTO_DIR}`);
  console.error('  با PARITY_PROTO_DIR مسیر صحیح را بده (انتظار: Knowledge/html2 در ریشهٔ مخزن).');
  process.exit(1);
}

await mkdir(OUT, { recursive: true });

const browser = await chromium.launch({ channel: 'chrome', headless: true });
const context = await browser.newContext({ viewport: { width: WIDTH, height: HEIGHT }, locale: 'fa-IR' });
const page = await context.newPage();

await page.addInitScript(() => {
  const style = document.createElement('style');
  style.textContent = '*,*::before,*::after{animation:none!important;transition:none!important}';
  document.addEventListener('DOMContentLoaded', () => document.head.appendChild(style));
});

let captured = 0;
for (const item of pages) {
  const slug = item.route.replace(/[^a-z0-9]+/gi, '_') || 'root';
  for (const [kind, url] of [
    ['app', `${BASE_URL}${resolvedRoutes.get(item.route) ?? item.route}`],
    ['proto', `file:///${PROTO_DIR}/${item.html}`],
  ]) {
    try {
      await page.goto(url, { waitUntil: 'networkidle', timeout: 30_000 });
      await page.waitForTimeout(400);
      // پروتوتایپ بعضی صفحه‌ها را با JS اسکرول می‌کند؛ برای مقایسهٔ منصفانه،
      // هر دو از بالای صفحه عکس گرفته می‌شوند.
      await page.evaluate(() => window.scrollTo(0, 0));
      await page.waitForTimeout(200);
      await page.screenshot({ path: path.join(OUT, `${kind}__${slug}.png`), fullPage: true });
      captured += 1;
    } catch (error) {
      console.error(`✘ ${kind} ${item.route}: ${error.message}`);
    }
  }
}

await browser.close();
console.log(`✔ ${captured} اسکرین‌شات در front/.preview/parity (${pages.length} صفحه)`);
