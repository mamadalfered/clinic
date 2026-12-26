import { useTranslation } from 'react-i18next';
import { cn } from '@/core/utils/cn';

const SIZES = {
  xs: 'h-3.5 w-3.5 border-2',
  sm: 'h-4 w-4 border-2',
  md: 'h-6 w-6 border-2',
  lg: 'h-9 w-9 border-[3px]',
};

/** چرخانٔ بارگذاری — هم‌رنگ متن فعلی. */
export const Spinner = ({ size = 'md', className, label }) => {
  const { t } = useTranslation('common');

  return (
    <span
      role="status"
      aria-label={label ?? t('ui.spinner.loading')}
      className={cn(
        'inline-block animate-spin rounded-full border-current border-e-transparent',
        SIZES[size] ?? SIZES.md,
        className,
      )}
    />
  );
};
