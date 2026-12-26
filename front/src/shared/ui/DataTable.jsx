import { cn } from '@/core/utils/cn';
import { Skeleton } from '@/shared/ui/Skeleton';

/**
 * جدول دادهٔ عمومی.
 *
 * columns: [{ key, header, render(row), align: 'start'|'center'|'end', className }]
 *
 * ⚠️ هر ستون باید render داشته باشد یا کلید متناظر در ردیف؛ رندر پیش‌فرض
 * ارزش خام است. برای دادهٔ تاریخ/عدد، همیشه render سفارشی بده تا فارسی
 * نمایش داده شود.
 */
export const DataTable = ({
  columns,
  rows = [],
  keyField = 'id',
  loading = false,
  empty,
  onRowClick,
  className,
  rowClassName,
  striped = false,
}) => {
  const showEmpty = !loading && rows.length === 0;

  return (
    <div className={cn('overflow-x-auto', className)}>
      <table className="w-full border-collapse text-sm tabular-nums">
        <thead>
          <tr className="border-b border-border bg-surface-2">
            {columns.map((column) => (
              <th
                key={column.key}
                scope="col"
                className={cn(
                  'sticky top-0 z-10 whitespace-nowrap bg-surface-2 px-4 py-3 text-xs font-semibold uppercase tracking-wide text-fg-muted',
                  column.align === 'center' && 'text-center',
                  column.align === 'end' && 'text-end',
                  column.align !== 'center' && column.align !== 'end' && 'text-start',
                  column.className,
                )}
              >
                {column.header}
              </th>
            ))}
          </tr>
        </thead>

        <tbody>
          {loading &&
            Array.from({ length: 5 }).map((_, rowIndex) => (
              <tr key={`skeleton-${rowIndex}`} className="border-b border-border/70">
                {columns.map((column) => (
                  <td key={column.key} className="px-4 py-3.5">
                    <Skeleton className="h-3.5" />
                  </td>
                ))}
              </tr>
            ))}

          {!loading &&
            rows.map((row, index) => (
              <tr
                key={row[keyField] ?? index}
                onClick={onRowClick ? () => onRowClick(row) : undefined}
                className={cn(
                  'border-b border-border/70 transition-colors last:border-0',
                  striped && index % 2 === 1 && 'bg-surface-2/40',
                  onRowClick && 'cursor-pointer hover:bg-primary-soft/60',
                  rowClassName,
                )}
              >
                {columns.map((column) => (
                  <td
                    key={column.key}
                    className={cn(
                      'px-4 py-3 text-fg',
                      column.align === 'center' && 'text-center',
                      column.align === 'end' && 'text-end',
                      column.cellClassName,
                    )}
                  >
                    {column.render ? column.render(row) : (row[column.key] ?? '—')}
                  </td>
                ))}
              </tr>
            ))}
        </tbody>
      </table>

      {showEmpty && <div className="border-t border-border">{empty}</div>}
    </div>
  );
};
