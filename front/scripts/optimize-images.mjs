/**
 * تولید نسخه‌های WebP تصاویر ثابت — ADR-026.
 *
 * برای هر `public/assets/img/*.jpg` نسخه‌های ۳۲۰/۶۴۰/۱۲۰۰ (و عرض اصلی اگر
 * کوچک‌تر است) می‌سازد و فهرست عرض‌های واقعی را در
 * `src/shared/ui/staticImageWidths.json` می‌نویسد تا `StaticImage` هرگز به
 * فایل ناموجود اشاره نکند.
 *
 * اجرا: `npm run optimize:images` — خروجی‌ها (WebPها و manifest) کامیت
 * می‌شوند تا بیلد/CI به sharp نیاز نداشته باشد.
 */
import { readdir, stat, writeFile } from 'node:fs/promises'
import path from 'node:path'
import sharp from 'sharp'

const BREAKPOINTS = [320, 640, 1200]
const QUALITY = 76
const directory = path.join(process.cwd(), 'public', 'assets', 'img')
const manifestPath = path.join(
  process.cwd(),
  'src',
  'shared',
  'ui',
  'staticImageWidths.json'
)

const files = (await readdir(directory)).filter((name) => /\.jpe?g$/i.test(name))

const manifest = {}
let written = 0
let savedBytes = 0

for (const name of files) {
  const source = path.join(directory, name)
  const metadata = await sharp(source).metadata()
  const sourceWidth = metadata.width ?? 1200

  let widths = BREAKPOINTS.filter((width) => width <= sourceWidth)
  if (widths.length === 0) widths = [sourceWidth]
  else if (sourceWidth < BREAKPOINTS.at(-1)) widths = [...widths, sourceWidth]
  widths = [...new Set(widths)].sort((a, b) => a - b)

  const originalBytes = (await stat(source)).size
  const base = name.replace(/\.jpe?g$/i, '')

  for (const width of widths) {
    await sharp(source)
      .resize({ width, withoutEnlargement: true })
      .webp({ quality: QUALITY })
      .toFile(path.join(directory, `${base}-${width}.webp`))

    written += 1
  }

  const largest = path.join(directory, `${base}-${widths.at(-1)}.webp`)
  const largestBytes = (await stat(largest)).size

  if (largestBytes < originalBytes) savedBytes += originalBytes - largestBytes

  manifest[name] = widths
}

await writeFile(manifestPath, `${JSON.stringify(manifest, null, 2)}\n`, 'utf8')

console.log(
  `optimize-images: ${files.length} تصویر، ${written} فایل WebP` +
    ` — صرفه‌جویی ${(savedBytes / 1024 / 1024).toFixed(2)} MB در بزرگ‌ترین نسخه`
)
