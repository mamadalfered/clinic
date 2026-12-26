import { cn } from '@/core/utils/cn';

/**
 * نشان برند کلینیک — لوگوی SVG + نام.
 * تنها منبع لوگو: `/assets/logo.svg` (اسپلش در index.html همین را درون‌خطی دارد).
 */
export const BrandLogo = ({
  size = 40,
  showText = true,
  title = 'کلینیک سلامت',
  subtitle,
  className,
  imgClassName,
}) => (
  <span className={cn('inline-flex items-center gap-2.5', className)}>
    <img
      src="/assets/logo.svg"
      alt={title}
      width={size}
      height={size}
      className={cn('shrink-0 rounded-xl', imgClassName)}
      style={{ width: size, height: size }}
      draggable={false}
    />
    {showText && (
      <span className="flex flex-col leading-none">
        <span className="text-headline-sm font-bold text-on-surface">{title}</span>
        {subtitle ? <span className="mt-0.5 text-label-sm font-semibold text-primary">{subtitle}</span> : null}
      </span>
    )}
  </span>
);
