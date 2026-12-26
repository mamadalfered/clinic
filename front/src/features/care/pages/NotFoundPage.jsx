/* صفحهٔ «پیدا نشد» — مسیرهای ناشناخته. */
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';

export default function NotFoundPage() {
  const { t } = useTranslation('shell');

  return (
    <div className="flex min-h-[60vh] flex-col items-center justify-center gap-3 px-4 text-center">
      <span className="material-symbols-outlined text-[48px] text-outline">search_off</span>
      <h1 className="text-lg font-bold">{t('notFound.title')}</h1>
      <p className="text-sm text-on-surface-variant">{t('notFound.body')}</p>
      <Link to="/" className="rounded-xl bg-primary px-4 py-2 text-sm font-bold text-primary-fg">
        {t('header.backHome')}
      </Link>
    </div>
  );
}
