import { readdir, readFile } from 'node:fs/promises';
import path from 'node:path';

const ROOT = process.argv[2];
const SRC = path.join(ROOT, 'src');

const walk = async (dir) => {
  const out = [];
  for (const entry of await readdir(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) out.push(...(await walk(full)));
    else if (/\.(jsx?|mjs)$/.test(entry.name)) out.push(full);
  }
  return out;
};

/* ---- routes: خط‌های <Route ...> و </Route> با پشتهٔ پیشوند ---- */
const routerSrc = await readFile(path.join(SRC, 'app/router/AppRouter.jsx'), 'utf8');
const routes = [];
const stack = [''];

/** پایان تگ را با احتساب آکولادهای element={...} پیدا می‌کند. */
const findTagEnd = (src, start) => {
  let depth = 0;
  let quote = null;
  for (let i = start; i < src.length; i += 1) {
    const ch = src[i];
    if (quote) { if (ch === quote) quote = null; continue; }
    if (ch === '"' || ch === "'" || ch === '`') { quote = ch; continue; }
    if (ch === '{') depth += 1;
    else if (ch === '}') depth -= 1;
    else if (ch === '>' && depth === 0) return i;
  }
  return -1;
};

let cursor = 0;
while (cursor < routerSrc.length) {
  const open = routerSrc.indexOf('<Route', cursor);
  const close = routerSrc.indexOf('</Route>', cursor);

  if (close !== -1 && (open === -1 || close < open)) {
    stack.pop();
    cursor = close + '</Route>'.length;
    continue;
  }
  if (open === -1) break;

  const end = findTagEnd(routerSrc, open);
  const tag = routerSrc.slice(open, end + 1);
  const selfClosing = /\/\s*>$/.test(tag);
  const attr = tag.match(/path="([^"]*)"/);
  const base = stack.at(-1);
  let full = base;

  if (attr) {
    const p = attr[1];
    full = p.startsWith('/') ? p : `${base}/${p}`.replace(/\/+/g, '/');
    full = full.replace(/\/$/, '') || '/';
    routes.push(full);
  }

  if (!selfClosing) stack.push(full);
  cursor = end + 1;
}

const toRe = (r) =>
  new RegExp(
    '^' +
      r
        .replace(/[.*+?^${}()|[\]\\]/g, '\\$&')
        .replace(/:slug|:id/g, '[^/]+')
        .replace(/\*$/, '.*') +
      '/?$',
  );
const patterns = routes.map((r) => ({ route: r, re: toRe(r) }));
const isKnown = (href) => {
  const clean = href.split('?')[0].split('#')[0].replace(/\/$/, '') || '/';
  if (clean === '/' || clean === '/404') return true;
  return patterns.some((p) => p.re.test(clean));
};

/* ---- sidebar ---- */
const sidebarSrc = await readFile(path.join(SRC, 'app/navigation/panelSidebars.js'), 'utf8');
const sidebars = {};
let panel = null;
for (const line of sidebarSrc.split(/\r?\n/)) {
  const p = line.match(/^ {2}(\w+):\s*\[/);
  if (p) { panel = p[1]; sidebars[panel] = []; }
  const h = line.match(/href: '([^']+)'/);
  if (h && panel) sidebars[panel].push(h[1]);
}

/* ---- in-page links ---- */
const files = await walk(SRC);
const links = [];
for (const file of files) {
  const src = await readFile(file, 'utf8');
  const rel = path.relative(ROOT, file);
  const re = /to=["'](\/[^"'`]*)["']|to=\{`(\/[^`]*)`\}|navigate\(`(\/[^`]*)`|href="(\/[^"]*)"/g;
  let lm;
  while ((lm = re.exec(src))) {
    const href = lm[1] ?? lm[2] ?? lm[3] ?? lm[4];
    if (!href) continue;
    links.push({ file: rel, href: href.replace(/\$\{[^}]*\}/g, ':param') });
  }
}

const deadSidebar = [...new Set(Object.entries(sidebars).flatMap(([name, hrefs]) =>
  hrefs.filter((h) => !isKnown(h)).map((h) => `${name}: ${h}`),
))];

const grouped = links.filter((l) => !isKnown(l.href)).reduce((acc, l) => {
  (acc[l.href] ??= new Set()).add(l.file);
  return acc;
}, {});

const deadLinks = Object.entries(grouped).map(
  ([href, set]) => `${href}  ←  ${[...set].slice(0, 2).join(', ')}`,
);

console.log(`مسیرها: ${routes.length}`);
console.log(
  `آیتم‌های منو: ${Object.entries(sidebars)
    .map(([key, hrefs]) => `${key}=${hrefs.length}`)
    .join(' ')}`,
);

if (deadSidebar.length === 0 && deadLinks.length === 0) {
  console.log('✔ همهٔ آیتم‌های منو و لینک‌های داخلی به مسیر واقعی می‌رسند.');
  process.exit(0);
}

if (deadSidebar.length) {
  console.error('✖ منوی بدون مسیر:');
  deadSidebar.forEach((item) => console.error('   ', item));
}

if (deadLinks.length) {
  console.error('✖ لینک داخلی بدون مسیر:');
  deadLinks.forEach((item) => console.error('   ', item));
}

process.exit(1);
