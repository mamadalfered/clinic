import { QueryState } from '@/shared/ui/QueryState';

/**
 * مرز پرس‌وجو — یک نقطه برای حالت‌های بارگذاری/خطا/خالی.
 *
 * چرا: هر صفحه‌ای که با API کار می‌کند سه حالت دارد؛ اگر هر صفحه خودش
 * `isLoading`/`isError` را دستی رندر کند، ظاهر و پیام‌ها ناهمگون می‌شوند و
 * یک صفحه ممکن است حالت خطا را فراموش کند (کاربر صفحهٔ خالی می‌بیند).
 *
 * استفاده:
 * ```jsx
 * <QueryBoundary query={jobsQuery} empty={!jobs.length} skeleton={<JobListSkeleton />}>
 *   {(jobs) => <JobList items={jobs} />}
 * </QueryBoundary>
 * ```
 *
 * ⚠️ `children` تابع است؛ دادهٔ آماده به آن داده می‌شود تا صفحه مجبور نباشد
 * `data?.items ?? []` را تکرار کند.
 * ⚠️ `empty` صریح است چون «آرایهٔ خالی» تنها معیار نیست (مثلاً صفحهٔ رزومه
 * با `null` هم خالی است).
 */
export const QueryBoundary = ({
  query,
  children,
  skeleton,
  empty,
  emptyTitle,
  emptyDescription,
  emptyAction,
  errorTitle,
  errorMessage,
  className,
}) => {
  const { data, isPending, isError, error, refetch } = query ?? {};

  const isEmpty =
    empty === true ||
    (empty === undefined && (data == null || (Array.isArray(data) && data.length === 0)));

  return (
    <QueryState
      isPending={isPending}
      isError={isError}
      error={error}
      isEmpty={isEmpty}
      skeleton={skeleton}
      emptyTitle={emptyTitle}
      emptyDescription={emptyDescription}
      emptyAction={emptyAction}
      errorTitle={errorTitle}
      errorMessage={errorMessage}
      onRetry={refetch}
      className={className}
    >
      {() => children(data)}
    </QueryState>
  );
};
