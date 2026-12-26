/**
 * تصویر ثابت با WebP و srcset — ADR-026.
 *
 * فقط برای دارایی‌های `/assets/img/*.jpg` که `npm run optimize:images` نسخه‌های
 * WebPشان را ساخته است. عرض‌های موجود از manifest خوانده می‌شود تا هیچ‌وقت به
 * فایل ناموجود اشاره نکنیم؛ آدرس‌های دیگر (تصویر آپلودی API) همان `<img>` ساده
 * با lazy/eager می‌مانند.
 *
 * `display: contents` روی `<picture>` است تا کلاس‌های چیدمان والد (w-24 h-24،
 * w-full h-full …) مثل قبل روی خود تصویر بنشینند.
 */
import widthsByFile from './staticImageWidths.json'

const STATIC_ASSET = /\/assets\/img\/([^/]+\.jpe?g)$/i

const variant = (src, width) => src.replace(/\.(jpe?g)$/i, `-${width}.webp`)

export default function StaticImage({
  src,
  alt = '',
  widths,
  sizes = '100vw',
  priority = false,
  className = '',
  ...rest
}) {
  const loading = priority ? 'eager' : 'lazy'
  const match = STATIC_ASSET.exec(src ?? '')
  const available = widths ?? (match ? widthsByFile[match[1]] : undefined)

  if (!available?.length) {
    return (
      <img
        src={src}
        alt={alt}
        sizes={sizes}
        className={className}
        loading={loading}
        decoding="async"
        {...rest}
      />
    )
  }

  const srcSet = available.map((width) => `${variant(src, width)} ${width}w`).join(', ')

  return (
    <picture className="contents">
      <source type="image/webp" srcSet={srcSet} sizes={sizes} />
      <img
        src={src}
        alt={alt}
        srcSet={srcSet}
        sizes={sizes}
        className={className}
        loading={loading}
        decoding="async"
        fetchPriority={priority ? 'high' : 'auto'}
        {...rest}
      />
    </picture>
  )
}
