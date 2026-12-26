import { cn } from '@/core/utils/cn';

/**
 * نمودار روند فشرده (sparkline) — طبق ترند ۲۰۲۶: روند باید در یک نگاه خوانده
 * شود، نه با جدول/میله‌های تکراری. SVG خالص، بدون وابستگی.
 *
 * ⚠️ محور زمان همیشه چپ‌به‌راست است (حتی در چیدمان RTL)، پس ریشه dir="ltr".
 * رنگ از currentColor می‌آید؛ والد با text-primary/text-success … آن را ست می‌کند.
 *
 * values: آرایهٔ اعداد (حداقل ۲). height/x: ارتفاع و عرض viewBox.
 */
export const Sparkline = ({ values = [], className, height = 40, area = true, strokeWidth = 2 }) => {
  const nums = values.map((v) => Number(v) || 0);
  const w = 100;
  const h = height;

  if (nums.length < 2) {
    return (
      <div
        dir="ltr"
        className={cn('flex items-center justify-center text-[11px] text-fg-subtle', className)}
        style={{ height: h }}
      >
        —
      </div>
    );
  }

  const min = Math.min(...nums);
  const max = Math.max(...nums);
  const span = max - min || 1;
  const stepX = w / (nums.length - 1);
  const pad = strokeWidth;
  const usableH = h - pad * 2;

  const points = nums.map((n, i) => {
    const x = i * stepX;
    const y = pad + usableH - ((n - min) / span) * usableH;
    return [x, y];
  });

  const line = points.map(([x, y], i) => `${i ? 'L' : 'M'}${x.toFixed(2)},${y.toFixed(2)}`).join(' ');
  const areaPath = `${line} L${w},${h} L0,${h} Z`;
  const last = points[points.length - 1];

  return (
    <svg
      dir="ltr"
      viewBox={`0 0 ${w} ${h}`}
      preserveAspectRatio="none"
      className={cn('w-full', className)}
      style={{ height: h }}
      role="img"
      aria-hidden="true"
    >
      {area && (
        <path
          d={areaPath}
          fill="currentColor"
          fillOpacity="0.12"
          stroke="none"
        />
      )}
      <path
        d={line}
        fill="none"
        stroke="currentColor"
        strokeWidth={strokeWidth}
        strokeLinecap="round"
        strokeLinejoin="round"
        vectorEffect="non-scaling-stroke"
      />
      <circle cx={last[0]} cy={last[1]} r={strokeWidth + 0.5} fill="currentColor" />
    </svg>
  );
};
