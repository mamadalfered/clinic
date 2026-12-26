import { useTranslation } from 'react-i18next';
import { cn } from '@/core/utils/cn';
import { toLocalizedDigits } from '@/core/utils/persianNumber';

/**
 * صفحه‌بندی.
 *
 * ⚠️ صفحه‌های ۱، آخر و همسایه‌های صفحهٔ جاری نمایش داده می‌شوند؛ رندر همهٔ
 * شماره‌ها با هزار رکورد، نوار را غیرقابل‌استفاده می‌کند.
 */
const buildPages = (page, totalPages) => {
  if (totalPages <= 7) {
    return Array.from({ length: totalPages }, (_, index) => index + 1);
  }

  const pages = new Set([1, totalPages, page, page - 1, page + 1]);
  if (page <= 3) [2, 3, 4].forEach((item) => pages.add(item));
  if (page >= totalPages - 2) [totalPages - 1, totalPages - 2, totalPages - 3].forEach((item) => pages.add(item));

  return [...pages].filter((item) => item >= 1 && item <= totalPages).sort((a, b) => a - b);
};

export const Pagination = ({ page, totalPages, totalCount, pageSize, onChange, className }) => {
  const { t } = useTranslation('common');

  if (!totalPages || totalPages <= 1) return null;

  const pages = buildPages(page, totalPages);

  const change = (next) => {
    if (next < 1 || next > totalPages || next === page) return;
    onChange?.(next);
  };

  const rangeStart = (page - 1) * pageSize + 1;
  const rangeEnd = Math.min(page * pageSize, totalCount ?? page * pageSize);

  return (
    <div className={cn('flex flex-wrap items-center justify-between gap-3', className)}>
      <p className="text-xs text-fg-muted">
        {t('ui.pagination.showing', {
          from: toLocalizedDigits(rangeStart),
          to: toLocalizedDigits(rangeEnd),
          total: toLocalizedDigits(totalCount ?? '—'),
        })}
      </p>

      <nav className="flex items-center gap-1" aria-label={t('ui.pagination.aria')}>
        <button
          type="button"
          onClick={() => change(page - 1)}
          disabled={page <= 1}
          className="rounded-md px-2 py-1 text-sm text-fg-muted transition-colors hover:bg-surface-2 disabled:opacity-40"
          aria-label={t('ui.pagination.previous')}
        >
          ‹
        </button>

        {pages.map((item, index) => {
          const previous = pages[index - 1];
          const hasGap = previous && item - previous > 1;

          return (
            <span key={item} className="flex items-center gap-1">
              {hasGap && <span className="px-1 text-fg-subtle">…</span>}
              <button
                type="button"
                onClick={() => change(item)}
                aria-current={item === page ? 'page' : undefined}
                className={cn(
                  'h-8 min-w-8 rounded-md px-2 text-sm transition-colors',
                  item === page
                    ? 'bg-primary text-primary-fg font-bold'
                    : 'text-fg-muted hover:bg-surface-2',
                )}
              >
                {toLocalizedDigits(item)}
              </button>
            </span>
          );
        })}

        <button
          type="button"
          onClick={() => change(page + 1)}
          disabled={page >= totalPages}
          className="rounded-md px-2 py-1 text-sm text-fg-muted transition-colors hover:bg-surface-2 disabled:opacity-40"
          aria-label={t('ui.pagination.next')}
        >
          ›
        </button>
      </nav>
    </div>
  );
};
