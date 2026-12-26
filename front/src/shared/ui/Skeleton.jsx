import { cn } from '@/core/utils/cn';

export const Skeleton = ({ className }) => (
  <div className={cn('skeleton h-4 w-full', className)} aria-hidden="true" />
);

export const SkeletonText = ({ lines = 3, className }) => (
  <div className={cn('space-y-2', className)}>
    {Array.from({ length: lines }).map((_, index) => (
      <div
        key={index}
        className="skeleton h-3.5"
        style={{ width: `${100 - index * 12}%` }}
        aria-hidden="true"
      />
    ))}
  </div>
);
