import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { LanguageSwitcher } from '@/shared/ui/LanguageSwitcher';
import { BrandLogo } from '@/shared/ui/BrandLogo';
import { AccountMenu } from './AccountMenu';

/**
 * هدر سراسری کلینیک — لوگو + برند، سوییچ زبان و منوی حساب.
 *
 * گونه‌ها: `default` (صفحهٔ خانه) و `auth` (ورود — با دکمهٔ بستن).
 */
const HeaderIconButton = ({ label, icon, onClick }) => (
  <button
    type="button"
    aria-label={label}
    onClick={onClick}
    className="flex h-11 w-11 items-center justify-center rounded-xl text-on-surface transition-colors hover:bg-surface-container-high active:scale-95"
  >
    <span className="material-symbols-outlined text-[22px]">{icon}</span>
  </button>
);

const Brand = ({ title, subtitle }) => (
  <Link to="/" className="flex shrink-0 items-center">
    <BrandLogo title={title} subtitle={subtitle} />
  </Link>
);

export const AppHeader = ({ variant = 'default', panel = null }) => {
  const navigate = useNavigate();
  const location = useLocation();
  const { t } = useTranslation('shell');

  const brand = panel
    ? { title: panel.brand, subtitle: t(panel.labelKey), logo: panel.logo }
    : { title: t('header.appTitle'), subtitle: t('header.brandSubtitle') };

  if (variant === 'auth') {
    return (
      <header className="glass fixed inset-x-0 top-0 z-50 border-b border-outline-variant/60 pt-safe shadow-header">
        <div className="flex h-16 items-center justify-between gap-2 px-4">
          <HeaderIconButton
            label={t('header.close')}
            icon="close"
            onClick={() => (location.key !== 'default' ? navigate(-1) : navigate('/'))}
          />
          <Brand {...brand} />
          <LanguageSwitcher className="h-9" />
        </div>
      </header>
    );
  }

  return (
    <header className="glass fixed inset-x-0 top-0 z-50 border-b border-outline-variant/60 pt-safe shadow-header">
      <div className="mx-auto flex h-16 max-w-7xl items-center justify-between gap-2 px-4 md:px-6 lg:px-8">
        <div className="flex min-w-0 items-center gap-1">
          {panel && (
            <button
              type="button"
              aria-label={t('header.back')}
              onClick={() => (location.key !== 'default' ? navigate(-1) : navigate('/clinic/appointments'))}
              className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl text-on-surface transition-colors hover:bg-surface-container-high active:scale-95 lg:hidden"
            >
              <span className="material-symbols-outlined text-[22px] icon-mirror">arrow_back</span>
            </button>
          )}
          <Brand {...brand} />
        </div>
        <div className="flex items-center gap-1 lg:gap-2">
          <LanguageSwitcher className="h-9" />
          <AccountMenu />
        </div>
      </div>
    </header>
  );
};
