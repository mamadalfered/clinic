#!/usr/bin/env node
/**
 * build-guide.mjs — تبدیل راهنمای Markdown به HTML خودکفا و قابل چاپ.
 *
 * استفاده (از ریشهٔ مخزن):
 *   node scripts/build-guide.mjs docs/guides/fa/admin.md
 *
 * خروجی کنار همان فایل با پسوند .html ساخته می‌شود. HTML هیچ وابستگی
 * خارجی (فونت/CDN) ندارد و دکمهٔ «چاپ / ذخیرهٔ PDF» دارد؛ برای PDF از
 * همان دیالوگ چاپ مرورگر (Save as PDF) استفاده می‌شود.
 *
 * فقط زیرمجموعهٔ Markdownی که در راهنماها به کار می‌رود پشتیبانی می‌شود:
 * سرتیترهای ۱ تا ۳، پاراگراف، فهرست ساده، جدول، نقل‌قول، خط جداکننده،
 * تصویر، پررنگ، کد درون‌خطی و لینک. تصویرها به‌صورت data URI جاسازی می‌شوند
 * تا HTML خودکفا بماند.
 */
import { readFile, stat, writeFile } from 'node:fs/promises';
import path from 'node:path';

const input = process.argv[2];

if (!input) {
  console.error('استفاده: node scripts/build-guide.mjs <path-to-markdown>');
  process.exit(1);
}

const mdPath = path.resolve(input);
const md = (await readFile(mdPath, 'utf8')).replace(/\r\n/g, '\n');

const escapeHtml = (value) =>
  value
    .replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;')
    .replaceAll('>', '&gt;')
    .replaceAll('"', '&quot;');

const slugCounts = new Map();

const slugify = (text) => {
  const base = text
    .replace(/[`*]/g, '')
    .replace(/[^\p{L}\p{N}\p{M}\s_-]/gu, '')
    .trim()
    .replace(/\s+/g, '-');

  const seen = slugCounts.get(base) ?? 0;
  slugCounts.set(base, seen + 1);
  return seen === 0 ? base : `${base}-${seen + 1}`;
};

const inline = (text) => {
  /* کد درون‌خطی جدا می‌شود تا escape و پررنگ روی محتوایش اثر نگذارد. */
  return text
    .split(/(`[^`]*`)/g)
    .map((part) => {
      if (part.startsWith('`') && part.endsWith('`') && part.length >= 2) {
        return `<code dir="ltr">${escapeHtml(part.slice(1, -1))}</code>`;
      }

      return escapeHtml(part)
        .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
        .replace(/\[([^\]]+)\]\(([^)\s]+)\)/g, '<a href="$2">$1</a>');
    })
    .join('');
};

const splitRow = (row) =>
  row
    .trim()
    .replace(/^\|/, '')
    .replace(/\|$/, '')
    .split('|')
    .map((cell) => cell.trim());

const isSeparator = (line) =>
  line.includes('|') &&
  splitRow(line).every((cell) => /^:?-{2,}:?$/.test(cell));

const isBlockStart = (line) =>
  /^#{1,6}\s/.test(line) ||
  /^[-*]\s+/.test(line) ||
  /^\d+\.\s+/.test(line) ||
  /^>\s?/.test(line) ||
  /^!\[[^\]]*\]\([^)]+\)\s*$/.test(line) ||
  /^---+\s*$/.test(line);

const blocks = [];
const headings = [];
let title = 'راهنمای کاربری';
let skippingToc = false;

const lines = md.split('\n');
let index = 0;

while (index < lines.length) {
  const line = lines[index];

  if (!line.trim()) {
    index += 1;
    continue;
  }

  const heading = line.match(/^(#{1,6})\s+(.*)$/);

  if (heading) {
    const level = heading[1].length;
    const text = heading[2].trim();

    if (level === 1) {
      title = text;
      index += 1;
      continue;
    }

    if (level === 2 && text === 'فهرست') {
      skippingToc = true;
      index += 1;
      continue;
    }

    if (skippingToc) {
      if (level === 2) skippingToc = false;
      else {
        index += 1;
        continue;
      }
    }

    if (level === 2 || level === 3) {
      const id = slugify(text);
      headings.push({ level, text, id });
      blocks.push({ type: 'heading', level, text, id });
    }

    index += 1;
    continue;
  }

  if (skippingToc) {
    index += 1;
    continue;
  }

  if (/^---+\s*$/.test(line)) {
    blocks.push({ type: 'hr' });
    index += 1;
    continue;
  }

  const image = line.match(/^!\[([^\]]*)\]\(([^)\s]+)\)\s*$/);

  if (image) {
    blocks.push({ type: 'image', alt: image[1].trim(), src: image[2] });
    index += 1;
    continue;
  }

  if (/^>\s?/.test(line)) {
    const buffer = [];
    while (index < lines.length && /^>\s?/.test(lines[index])) {
      buffer.push(lines[index].replace(/^>\s?/, ''));
      index += 1;
    }
    blocks.push({ type: 'quote', text: buffer.join(' ') });
    continue;
  }

  if (line.includes('|') && index + 1 < lines.length && isSeparator(lines[index + 1])) {
    const header = splitRow(line);
    index += 2;

    const rows = [];
    while (index < lines.length && lines[index].trim() && lines[index].includes('|')) {
      rows.push(splitRow(lines[index]));
      index += 1;
    }

    blocks.push({ type: 'table', header, rows });
    continue;
  }

  if (/^[-*]\s+/.test(line)) {
    const items = [];
    while (index < lines.length && /^[-*]\s+/.test(lines[index])) {
      let item = lines[index].replace(/^[-*]\s+/, '');
      index += 1;

      while (
        index < lines.length &&
        lines[index].trim() &&
        !isBlockStart(lines[index]) &&
        !lines[index].includes('|')
      ) {
        item += ` ${lines[index].trim()}`;
        index += 1;
      }

      items.push(item);
    }

    blocks.push({ type: 'ul', items });
    continue;
  }

  if (/^\d+\.\s+/.test(line)) {
    const items = [];
    while (index < lines.length && /^\d+\.\s+/.test(lines[index])) {
      let item = lines[index].replace(/^\d+\.\s+/, '');
      index += 1;

      while (
        index < lines.length &&
        lines[index].trim() &&
        !isBlockStart(lines[index]) &&
        !lines[index].includes('|')
      ) {
        item += ` ${lines[index].trim()}`;
        index += 1;
      }

      items.push(item);
    }

    blocks.push({ type: 'ol', items });
    continue;
  }

  const paragraph = [];

  while (
    index < lines.length &&
    lines[index].trim() &&
    !isBlockStart(lines[index]) &&
    !(lines[index].includes('|') && index + 1 < lines.length && isSeparator(lines[index + 1]))
  ) {
    paragraph.push(lines[index].trim());
    index += 1;
  }

  blocks.push({ type: 'p', text: paragraph.join(' ') });
}

const imageMime = {
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.webp': 'image/webp',
  '.svg': 'image/svg+xml',
};
const imageCache = new Map();

for (const block of blocks) {
  if (block.type !== 'image') continue;

  let dataUri = imageCache.get(block.src);

  if (!dataUri) {
    const imagePath = path.resolve(path.dirname(mdPath), block.src);
    const mime = imageMime[path.extname(imagePath).toLowerCase()] ?? 'application/octet-stream';
    dataUri = `data:${mime};base64,${(await readFile(imagePath)).toString('base64')}`;
    imageCache.set(block.src, dataUri);
  }

  block.dataUri = dataUri;
}

let firstParagraph = true;

const render = (block) => {
  switch (block.type) {
    case 'heading': {
      const tag = block.level === 2 ? 'h2' : 'h3';
      return `<${tag} id="${block.id}">${inline(block.text)}<a class="anchor" href="#${block.id}" aria-label="پیوند به این بخش">#</a></${tag}>`;
    }
    case 'p': {
      const cls = firstParagraph ? ' class="lead"' : '';
      firstParagraph = false;
      return `<p${cls}>${inline(block.text)}</p>`;
    }
    case 'quote':
      return `<blockquote>${inline(block.text)}</blockquote>`;
    case 'image':
      return `<figure class="shot"><img src="${block.dataUri}" alt="${escapeHtml(block.alt)}"><figcaption>${inline(block.alt)}</figcaption></figure>`;
    case 'hr':
      return '<hr>';
    case 'ul':
      return `<ul>${block.items.map((item) => `<li>${inline(item)}</li>`).join('')}</ul>`;
    case 'ol':
      return `<ol>${block.items.map((item) => `<li>${inline(item)}</li>`).join('')}</ol>`;
    case 'table':
      return [
        '<div class="table-wrap"><table>',
        `<thead><tr>${block.header.map((cell) => `<th>${inline(cell)}</th>`).join('')}</tr></thead>`,
        `<tbody>${block.rows
          .map((row) => `<tr>${row.map((cell) => `<td>${inline(cell)}</td>`).join('')}</tr>`)
          .join('')}</tbody>`,
        '</table></div>',
      ].join('');
    default:
      return '';
  }
};

const chapters = headings.filter((heading) => heading.level === 2);
const updatedDate = new Intl.DateTimeFormat('fa-IR', { dateStyle: 'long' }).format(
  (await stat(mdPath)).mtime,
);

const html = `<!doctype html>
<html lang="fa" dir="rtl">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="color-scheme" content="light">
<title>${escapeHtml(title)}</title>
<style>
  :root {
    --bg: #f3f6f2;
    --surface: #ffffff;
    --ink: #17211b;
    --muted: #5e6f63;
    --line: #dce6dd;
    --primary: #145c3a;
    --primary-2: #1f7a4d;
    --soft: #edf5ef;
    --accent: #b7791f;
    --accent-soft: #fdf6e7;
    --shadow: 0 18px 50px rgba(20, 60, 38, .09);
  }

  * { box-sizing: border-box; }

  html { scroll-behavior: smooth; }

  body {
    margin: 0;
    background: var(--bg);
    color: var(--ink);
    font-family: "Vazirmatn", "IRANSansX", "IRANSans", "Segoe UI", Tahoma, sans-serif;
    font-size: 16.5px;
    line-height: 1.95;
    -webkit-font-smoothing: antialiased;
  }

  ::selection { background: #cfe6d7; }

  .progress {
    position: fixed;
    inset-inline-start: 0;
    top: 0;
    z-index: 90;
    height: 3px;
    width: 0;
    background: linear-gradient(90deg, var(--primary), #43a06e);
    transition: width .12s linear;
  }

  .topbar {
    position: sticky;
    top: 0;
    z-index: 80;
    background: rgba(255, 255, 255, .88);
    backdrop-filter: blur(12px);
    border-bottom: 1px solid var(--line);
  }

  .topbar-inner {
    max-width: 1180px;
    margin: 0 auto;
    min-height: 62px;
    padding: 8px 24px;
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 16px;
  }

  .brand {
    display: flex;
    align-items: center;
    gap: 10px;
    font-weight: 800;
    color: var(--primary);
  }

  .brand-mark {
    width: 34px;
    height: 34px;
    border-radius: 11px;
    display: grid;
    place-items: center;
    background: var(--primary);
    color: #fff;
    font-size: 13px;
    letter-spacing: .3px;
  }

  .brand-sub {
    display: block;
    font-size: 11.5px;
    font-weight: 600;
    color: var(--muted);
    line-height: 1.4;
  }

  .top-actions { display: flex; align-items: center; gap: 12px; }

  .top-title {
    font-size: 13px;
    color: var(--muted);
  }

  .print-btn {
    display: inline-flex;
    align-items: center;
    gap: 7px;
    border: 0;
    border-radius: 12px;
    padding: 9px 16px;
    background: var(--primary);
    color: #fff;
    font: inherit;
    font-size: 13.5px;
    font-weight: 700;
    cursor: pointer;
    box-shadow: 0 8px 18px rgba(20, 92, 58, .18);
    transition: transform .15s, background .15s;
  }

  .print-btn:hover { background: var(--primary-2); transform: translateY(-1px); }
  .print-btn:active { transform: translateY(0); }
  .print-btn svg { width: 17px; height: 17px; }

  .shell {
    max-width: 1180px;
    margin: 0 auto;
    padding: 26px 24px 70px;
    display: grid;
    grid-template-columns: 282px minmax(0, 1fr);
    gap: 28px;
    align-items: start;
  }

  .cover {
    grid-column: 1 / -1;
    position: relative;
    overflow: hidden;
    border-radius: 26px;
    padding: 42px 46px 38px;
    background:
      radial-gradient(700px 300px at 8% -20%, rgba(120, 220, 165, .28), transparent 60%),
      linear-gradient(135deg, #0e3b26 0%, #155c3a 55%, #237a4e 100%);
    color: #fff;
    box-shadow: var(--shadow);
  }

  .cover::after {
    content: "";
    position: absolute;
    inset-inline-start: -70px;
    bottom: -120px;
    width: 320px;
    height: 320px;
    border-radius: 50%;
    border: 1px solid rgba(255, 255, 255, .16);
    box-shadow: 0 0 0 34px rgba(255, 255, 255, .04), 0 0 0 68px rgba(255, 255, 255, .025);
    pointer-events: none;
  }

  .badge {
    display: inline-flex;
    align-items: center;
    gap: 7px;
    padding: 6px 13px;
    border-radius: 999px;
    background: rgba(255, 255, 255, .13);
    border: 1px solid rgba(255, 255, 255, .22);
    font-size: 12.5px;
    font-weight: 700;
  }

  .badge-dot {
    width: 7px;
    height: 7px;
    border-radius: 50%;
    background: #8fe0ad;
    box-shadow: 0 0 0 4px rgba(143, 224, 173, .16);
  }

  .cover h1 {
    position: relative;
    z-index: 1;
    margin: 18px 0 10px;
    font-size: clamp(27px, 4vw, 40px);
    line-height: 1.45;
    letter-spacing: -.3px;
  }

  .cover p {
    position: relative;
    z-index: 1;
    margin: 0;
    max-width: 640px;
    color: rgba(255, 255, 255, .82);
    font-size: 15.5px;
  }

  .cover-meta {
    position: relative;
    z-index: 1;
    display: flex;
    flex-wrap: wrap;
    gap: 9px;
    margin-top: 24px;
  }

  .cover-meta span {
    padding: 6px 12px;
    border-radius: 10px;
    background: rgba(255, 255, 255, .1);
    border: 1px solid rgba(255, 255, 255, .16);
    font-size: 12.5px;
    color: rgba(255, 255, 255, .9);
  }

  .sidebar {
    position: sticky;
    top: 86px;
    max-height: calc(100vh - 108px);
    overflow: auto;
    overscroll-behavior: contain;
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 20px;
    padding: 18px 14px;
    box-shadow: 0 10px 30px rgba(20, 60, 38, .05);
    scrollbar-width: thin;
    scrollbar-color: #c8d6cb transparent;
  }

  .sidebar h2 {
    margin: 0 6px 10px;
    padding: 0 0 10px;
    border: 0;
    font-size: 13px;
    font-weight: 800;
    color: var(--muted);
    letter-spacing: .2px;
  }

  .toc { display: flex; flex-direction: column; gap: 2px; }

  .toc a {
    display: block;
    padding: 6.5px 10px;
    border-radius: 9px;
    border-inline-start: 2px solid transparent;
    color: #3e5146;
    text-decoration: none;
    font-size: 13px;
    line-height: 1.7;
    transition: background .15s, color .15s, border-color .15s;
  }

  .toc a:hover { background: var(--soft); color: var(--primary); }

  .toc a.active {
    background: var(--soft);
    border-inline-start-color: var(--primary);
    color: var(--primary);
    font-weight: 800;
  }

  .sidebar-note {
    margin: 14px 6px 0;
    padding-top: 12px;
    border-top: 1px dashed var(--line);
    font-size: 11.5px;
    line-height: 1.8;
    color: var(--muted);
  }

  main { min-width: 0; }

  .doc {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 22px;
    padding: 16px 44px 46px;
    box-shadow: 0 12px 38px rgba(20, 60, 38, .055);
  }

  main p {
    margin: 0 0 15px;
    color: #26352c;
    text-align: justify;
    text-align-last: right;
  }

  main p.lead {
    font-size: 17.5px;
    color: #1d2c23;
    border-inline-start: 3px solid var(--primary);
    padding-inline-start: 16px;
    margin-top: 26px;
  }

  main h2 {
    position: relative;
    margin: 44px 0 18px;
    padding: 0 0 12px;
    border-bottom: 1px solid var(--line);
    font-size: 24px;
    line-height: 1.55;
    color: var(--primary);
    scroll-margin-top: 86px;
  }

  main h2:first-of-type { margin-top: 24px; }

  main h2::before {
    content: "";
    position: absolute;
    inset-inline-start: 0;
    bottom: -1px;
    width: 76px;
    height: 3px;
    border-radius: 3px;
    background: linear-gradient(90deg, var(--primary), #58a97a);
  }

  main h3 {
    margin: 30px 0 12px;
    font-size: 18.5px;
    line-height: 1.65;
    color: #1c3b2a;
    scroll-margin-top: 86px;
  }

  .anchor {
    margin-inline-start: 8px;
    color: #b9cbbf;
    text-decoration: none;
    font-size: .68em;
    opacity: 0;
    transition: opacity .15s;
  }

  h2:hover .anchor, h3:hover .anchor, .anchor:focus { opacity: 1; }

  strong { color: #132019; font-weight: 800; }

  main a { color: var(--primary); text-underline-offset: 3px; }

  code {
    display: inline-block;
    padding: .1em .45em;
    border-radius: 6px;
    background: #f0f4f1;
    border: 1px solid #e1e9e3;
    color: #1f4f36;
    font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
    font-size: .86em;
    line-height: 1.6;
    unicode-bidi: embed;
  }

  blockquote {
    margin: 22px 0;
    padding: 16px 20px;
    background: var(--accent-soft);
    border-inline-start: 4px solid var(--accent);
    border-radius: 0 14px 14px 0;
    color: #5c4a26;
  }

  blockquote p { margin: 0; color: inherit; text-align: right; }

  .shot {
    margin: 22px 0 28px;
    padding: 10px;
    background: #fff;
    border: 1px solid var(--line);
    border-radius: 16px;
    box-shadow: 0 8px 24px rgba(15, 61, 46, .07);
  }

  .shot img {
    display: block;
    width: 100%;
    height: auto;
    border: 1px solid #eef2ed;
    border-radius: 10px;
  }

  .shot figcaption {
    margin-top: 10px;
    padding: 0 6px;
    color: #5b6b60;
    font-size: 12.6px;
    line-height: 1.9;
    text-align: center;
  }

  ul, ol { margin: 0 0 18px; padding-inline-start: 24px; }
  li { margin: 7px 0; padding-inline-start: 2px; }
  li::marker { color: var(--primary-2); font-weight: 700; }
  li > ul, li > ol { margin: 6px 0; }

  .table-wrap {
    margin: 20px 0 24px;
    overflow-x: auto;
    border: 1px solid var(--line);
    border-radius: 14px;
  }

  table {
    width: 100%;
    border-collapse: separate;
    border-spacing: 0;
    font-size: 14.2px;
    line-height: 1.8;
  }

  th, td {
    padding: 11px 14px;
    text-align: right;
    vertical-align: top;
    border-bottom: 1px solid var(--line);
  }

  th {
    background: var(--soft);
    color: var(--primary);
    font-size: 13.5px;
    font-weight: 800;
    white-space: nowrap;
  }

  tbody tr:nth-child(even) { background: #fafcf9; }
  tbody tr:last-child td { border-bottom: 0; }

  hr { margin: 30px 0; border: 0; border-top: 1px dashed var(--line); }

  .doc-footer {
    margin-top: 42px;
    padding-top: 18px;
    border-top: 1px solid var(--line);
    color: var(--muted);
    font-size: 12px;
    text-align: center;
  }

  .to-top {
    position: fixed;
    inset-inline-start: 22px;
    bottom: 22px;
    z-index: 70;
    width: 42px;
    height: 42px;
    display: grid;
    place-items: center;
    border: 1px solid var(--line);
    border-radius: 50%;
    background: #fff;
    color: var(--primary);
    box-shadow: 0 8px 24px rgba(20, 60, 38, .12);
    cursor: pointer;
    opacity: 0;
    visibility: hidden;
    transform: translateY(6px);
    transition: all .2s;
  }

  .to-top.show { opacity: 1; visibility: visible; transform: translateY(0); }
  .to-top svg { width: 19px; height: 19px; }

  @media (max-width: 980px) {
    .shell {
      grid-template-columns: 1fr;
      padding: 16px 14px 56px;
      gap: 16px;
    }
    .cover { padding: 30px 22px; border-radius: 20px; }
    .sidebar { position: static; max-height: 260px; order: 1; }
    main { order: 2; }
    .doc { padding: 8px 20px 34px; border-radius: 18px; }
    main h2 { font-size: 21px; margin-top: 34px; }
    main h3 { font-size: 17px; }
    .top-title { display: none; }
    .topbar-inner { padding: 8px 14px; }
    .brand-sub { display: none; }
  }

  @media (max-width: 560px) {
    body { font-size: 15.5px; }
    .cover h1 { font-size: 25px; }
    .cover-meta span { font-size: 11.5px; }
    .print-btn span { display: none; }
    .print-btn { padding: 9px 12px; border-radius: 10px; }
    main p { text-align: right; }
    th, td { padding: 9px 10px; }
  }

  @page { size: A4; margin: 16mm 14mm; }

  @media print {
    body {
      background: #fff;
      font-size: 11.2pt;
      line-height: 1.85;
      color: #111;
    }
    .topbar, .sidebar, .progress, .to-top, .print-btn, .anchor { display: none !important; }
    .shell { display: block; max-width: none; padding: 0; }
    .cover {
      padding: 0 0 16mm;
      margin: 0 0 10mm;
      border-radius: 0;
      background: none !important;
      color: #111;
      box-shadow: none;
      border-bottom: 2px solid #145c3a;
    }
    .cover::after { display: none; }
    .cover h1 { font-size: 25pt; margin-top: 10px; }
    .cover p { color: #333; }
    .badge {
      background: #edf5ef;
      border-color: #cfe3d6;
      color: #145c3a;
    }
    .badge-dot { background: #145c3a; box-shadow: none; }
    .cover-meta span {
      background: #f5f8f5;
      border-color: #dce6dd;
      color: #333;
    }
    .doc {
      border: 0;
      border-radius: 0;
      padding: 0;
      box-shadow: none;
    }
    main h2 {
      font-size: 17pt;
      margin-top: 8mm;
      page-break-after: avoid;
      break-after: avoid;
    }
    main h3 {
      font-size: 12.5pt;
      page-break-after: avoid;
      break-after: avoid;
    }
    main p.lead { margin-top: 0; }
    .table-wrap { overflow: visible; page-break-inside: avoid; break-inside: avoid; }
    table { font-size: 9.4pt; }
    tr, td, th { page-break-inside: avoid; break-inside: avoid; }
    li { page-break-inside: avoid; break-inside: avoid; }
    .shot {
      margin: 4mm 0 6mm;
      padding: 2mm;
      border-radius: 6px;
      box-shadow: none;
      page-break-inside: avoid;
      break-inside: avoid;
    }
    .shot img { max-height: 118mm; object-fit: contain; }
    .shot figcaption { margin-top: 2mm; font-size: 8.6pt; }
    a { color: inherit; text-decoration: none; }
    code { background: #f4f4f4; border-color: #e3e3e3; }
    .doc-footer { color: #666; }
  }
</style>
</head>
<body>
<div class="progress" id="progress"></div>

<header class="topbar">
  <div class="topbar-inner">
    <div class="brand">
      <span class="brand-mark">iF</span>
      <span>iFarm Plus<span class="brand-sub">راهنمای کاربری</span></span>
    </div>
    <div class="top-actions">
      <span class="top-title">${escapeHtml(title)}</span>
      <button class="print-btn" type="button" onclick="window.print()" title="چاپ یا ذخیره به‌صورت PDF">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M6 9V2h12v7"/><path d="M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2"/><rect x="6" y="14" width="12" height="8"/></svg>
        <span>چاپ / ذخیرهٔ PDF</span>
      </button>
    </div>
  </div>
</header>

<div class="shell">
  <section class="cover">
    <span class="badge"><span class="badge-dot"></span> راهنمای کاربری</span>
    <h1>${escapeHtml(title)}</h1>
    <p>راهنمای گام‌به‌گام برای کاربر نهایی؛ از ورود و شناخت پنل تا کارهای روزمره، محدودیت‌ها و پرسش‌های متداول.</p>
    <div class="cover-meta">
      <span>${chapters.length} بخش</span>
      <span>نسخهٔ ۱.۰</span>
      <span>${escapeHtml(updatedDate)}</span>
    </div>
  </section>

  <aside class="sidebar">
    <h2>در این راهنما</h2>
    <nav class="toc">
      ${chapters.map((chapter) => `<a href="#${chapter.id}">${inline(chapter.text)}</a>`).join('\n      ')}
    </nav>
    <p class="sidebar-note">برای مطالعهٔ آفلاین یا ارسال به کاربر، از دکمهٔ «چاپ / ذخیرهٔ PDF» استفاده کنید.</p>
  </aside>

  <main>
    <article class="doc">
      ${blocks.map(render).join('\n      ')}
      <footer class="doc-footer">راهنمای کاربری iFarm Plus — آخرین به‌روزرسانی: ${escapeHtml(updatedDate)}</footer>
    </article>
  </main>
</div>

<button class="to-top" id="toTop" type="button" aria-label="بازگشت به بالا">
  <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m18 15-6-6-6 6"/></svg>
</button>

<script>
  (() => {
    const progress = document.getElementById('progress');
    const toTop = document.getElementById('toTop');

    const onScroll = () => {
      const doc = document.documentElement;
      const max = doc.scrollHeight - doc.clientHeight;
      progress.style.width = (max > 0 ? (doc.scrollTop / max) * 100 : 0) + '%';
      toTop.classList.toggle('show', doc.scrollTop > 700);
    };

    document.addEventListener('scroll', onScroll, { passive: true });
    onScroll();

    toTop.addEventListener('click', () => window.scrollTo({ top: 0, behavior: 'smooth' }));

    const links = new Map(
      [...document.querySelectorAll('.toc a')].map((link) => [link.getAttribute('href').slice(1), link])
    );

    const observer = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (!entry.isIntersecting) return;
          links.forEach((link) => link.classList.remove('active'));
          links.get(entry.target.id)?.classList.add('active');
        });
      },
      { rootMargin: '-15% 0px -72% 0px', threshold: 0 }
    );

    document.querySelectorAll('main h2[id]').forEach((heading) => observer.observe(heading));
  })();
</script>
</body>
</html>
`;

const htmlPath = mdPath.replace(/\.md$/i, '.html');
await writeFile(htmlPath, html, 'utf8');
console.log(`✔ ${path.relative(process.cwd(), htmlPath)} (${(Buffer.byteLength(html) / 1024).toFixed(1)} KB)`);
