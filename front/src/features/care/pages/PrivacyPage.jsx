/* صفحهٔ «حریم خصوصی» — placeholder؛ متن نهایی در فاز امکانات. */
import { Link } from 'react-router-dom';
import { useTranslation } from 'react-i18next';

export default function PrivacyPage() {
  const { t } = useTranslation('shell');

  return (
    <div className="mx-auto max-w-2xl px-4 py-10">
      <h1 className="mb-3 text-xl font-bold">{t('legal.privacyTitle')}</h1>
      <p className="text-sm leading-7 text-on-surface-variant">{t('legal.privacyBody')}</p>
      <Link
        to="/"
        className="mt-6 inline-block rounded-xl bg-primary px-4 py-2 text-sm font-bold text-primary-fg"
      >
        {t('header.backHome')}
      </Link>
    </div>
  );
}
