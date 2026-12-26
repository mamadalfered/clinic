import { useTranslation } from 'react-i18next';

/** بارگذاری صفحه — آیکون کلینیک به‌جای اسپینر عمومی. */
export const PageLoader = ({ label }) => {
  const { t } = useTranslation('shell');

  return (
    <div className="flex min-h-[60vh] flex-col items-center justify-center gap-3 text-fg-muted">
      <span
        aria-hidden="true"
        className="material-symbols-outlined text-[56px] text-primary"
      >
        local_hospital
      </span>
      <p className="text-xs">{label ?? t('pageLoader.label')}</p>
    </div>
  );
};
