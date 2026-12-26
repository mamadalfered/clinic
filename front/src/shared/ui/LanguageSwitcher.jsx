import { useTranslation } from 'react-i18next';
import { LANGUAGES } from '@/core/i18n/languages';
import { useLanguage } from '@/core/i18n/useLanguage';
import { useSiteConfig } from '@/shared/hooks/useSiteConfig';
import { cn } from '@/core/utils/cn';

/**
 * انتخاب زبان — فقط زبان‌هایی که ادمین در تنظیمات سایت فعال کرده است.
 *
 * اگر تنها یک زبان فعال باشد، هیچ دکمه‌ای نمایش داده نمی‌شود. تا وقتی
 * پیکربندی سایت نرسیده سوییچ مخفی می‌ماند تا گزینهٔ غیرمجاز دیده نشود.
 * قواعد افزودن زبان در `front/docs/I18N.md` §۵ و §۶ آمده است.
 */
export const LanguageSwitcher = ({ className }) => {
  const { t } = useTranslation('common');
  const { language, changeLanguage } = useLanguage();
  const { languages, isLoaded } = useSiteConfig();

  if (!isLoaded || languages.length < 2 || !languages.includes(language)) return null;

  return (
    <label
      className={cn(
        'inline-flex h-10 items-center gap-1.5 rounded-xl bg-surface-container-low px-2 text-label-md text-on-surface sm:px-2.5',
        className,
      )}
    >
      <span className="material-symbols-outlined hidden text-[20px] text-outline sm:inline" aria-hidden="true">
        language
      </span>
      <span className="sr-only">{t('language.switch')}</span>
      <select
        value={language}
        onChange={(event) => changeLanguage(event.target.value)}
        aria-label={t('language.switch')}
        className="h-full cursor-pointer appearance-none bg-transparent pe-1 text-label-md font-medium text-on-surface outline-none focus-visible:ring-2 focus-visible:ring-primary/40"
      >
        {languages.map((code) => (
          <option key={code} value={code} dir={LANGUAGES[code].dir}>
            {LANGUAGES[code].nativeLabel}
          </option>
        ))}
      </select>
    </label>
  );
};
