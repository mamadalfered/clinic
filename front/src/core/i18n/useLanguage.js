import { useTranslation } from 'react-i18next';
import {
  DEFAULT_LANGUAGE,
  getLanguageMeta,
  isSupportedLanguage,
  selectableLanguages,
} from './languages';
import { setLanguage } from './index';

/** زبان جاری + جهت + تغییر زبان — برای سوییچ و کامپوننت‌های وابسته به dir. */
export const useLanguage = () => {
  const { i18n } = useTranslation();
  const language = isSupportedLanguage(i18n.language) ? i18n.language : DEFAULT_LANGUAGE;
  const meta = getLanguageMeta(language);

  return {
    language,
    meta,
    dir: meta.dir,
    isRtl: meta.dir === 'rtl',
    languages: selectableLanguages(),
    changeLanguage: setLanguage,
  };
};
