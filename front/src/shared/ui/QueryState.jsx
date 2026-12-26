import { EmptyState, ErrorState } from '@/shared/ui/States';
import { Skeleton, SkeletonText } from '@/shared/ui/Skeleton';

const DefaultSkeleton = () => (
  <div className="space-y-3 p-4">
    <Skeleton className="h-6 w-40" />
    <SkeletonText lines={4} />
  </div>
);

/**
 * رندر سه‌حالتهٔ یک پرس‌وجو.
 *
 * ⚠️ ترتیب بررسی مهم است: ابتدا بارگذاری، بعد خطا، بعد خالی. اگر خطا پیش از
 * بارگذاری بررسی شود، در اولین رندر (که هنوز خطایی نیست) صفحهٔ خالی می‌بینیم.
 */
export const QueryState = ({
  isPending,
  isError,
  error,
  isEmpty,
  skeleton,
  emptyTitle,
  emptyDescription,
  emptyAction,
  errorTitle,
  errorMessage,
  onRetry,
  className,
  children,
}) => {
  if (isPending) return skeleton ?? <DefaultSkeleton />;

  if (isError) {
    return (
      <ErrorState
        className={className}
        title={errorTitle}
        message={errorMessage ?? error?.message}
        onRetry={onRetry}
      />
    );
  }

  if (isEmpty) {
    return (
      <EmptyState
        className={className}
        title={emptyTitle}
        description={emptyDescription}
        action={emptyAction}
      />
    );
  }

  return children();
};
