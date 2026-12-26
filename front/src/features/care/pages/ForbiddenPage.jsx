/* صفحهٔ «دسترسی مجاز نیست» — مقصد ریدایرکت RequirePermission. */
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';

export default function ForbiddenPage() {
  const { t } = useTranslation('shell');

  return (
    <div className="flex min-h-[60vh] flex-col items-center justify-center gap-3 px-4 text-center">
      <span className="material-symbols-outlined text-[48px] text-error">block</span>
      <h1 className="text-lg font-bold">{t('forbidden.title')}</h1>
      <p className="text-sm text-on-surface-variant">{t('forbidden.body')}</p>
      <Link to="/" className="rounded-xl bg-primary px-4 py-2 text-sm font-bold text-primary-fg">
        {t('header.backHome')}
      </Link>
    </div>
  );
}
