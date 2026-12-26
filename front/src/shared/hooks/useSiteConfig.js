import { useEffect } from 'react';
import { useQuery } from '@tanstack/react-query';
import { publicApi } from '@/core/api/http';
import { QUERY_KEYS } from '@/core/api/queryKeys';
import { selectableLanguages } from '@/core/i18n/languages';
import { readSiteConfigCache, writeSiteConfigCache } from '@/core/i18n/siteConfigCache';

const sanitizeList = (value) =>
  Array.isArray(value) ? value.filter((item) => typeof item === 'string' && item.length > 0) : [];

/**
 * پیکربندی عمومی سایت — زبان‌ها و کشورهای فعال که ادمین انتخاب کرده است.
 *
 * - `languages` همیشه حداقل زبان پیش‌فرض رجیستری را دارد؛ اگر ادمین بیش از
 *   یکی را فعال کند سوییچ زبان نمایش داده می‌شود.
 * - `defaultLanguage` زبان پیش‌فرضی است که ادمین انتخاب کرده و همیشه عضوی از
 *   `languages` است (نبودش ⇒ اولین زبان فعال).
 * - `countries` خالی یعنی «محدودیتی نیست» (همهٔ کشورها).
 * - پاسخ در localStorage کش می‌شود تا راه‌اندازی بعدی i18n بلافاصله زبان
 *   مجاز را بداند (بدون پرش یک‌فریمی).
 * - در خطای شبکه، فهرست رجیستری/همهٔ کشورها (رفتار قبلی) استفاده می‌شود.
 */
export const useSiteConfig = () => {
  const query = useQuery({
    queryKey: QUERY_KEYS.site.config,
    queryFn: () => publicApi.get('/site/config'),
    staleTime: 5 * 60_000,
    gcTime: Infinity,
    retry: 1,
  });

  useEffect(() => {
    if (query.data) writeSiteConfigCache(query.data);
  }, [query.data]);

  const ready = selectableLanguages();
  const cached = readSiteConfigCache();
  const serverLanguages = sanitizeList(query.data?.languages);
  const enabled = serverLanguages.filter((code) => ready.includes(code));
  const fallbackLanguages = cached?.languages.filter((code) => ready.includes(code)) ?? [];
  const languages = enabled.length ? enabled : fallbackLanguages.length ? fallbackLanguages : ready;
  const countries = query.data
    ? sanitizeList(query.data.countries)
    : (cached?.countries ?? []);
  const defaultLanguage = languages.includes(query.data?.defaultLanguage)
    ? query.data.defaultLanguage
    : languages.includes(cached?.defaultLanguage)
      ? cached.defaultLanguage
      : languages[0];

  return {
    languages,
    countries,
    defaultLanguage,
    mediaLimits: query.data?.mediaLimits ?? {
      logoMaxKb: 512,
      logoWidth: 512,
      logoHeight: 512,
      bannerMaxKb: 2048,
      bannerWidth: 1600,
      bannerHeight: 500,
      projectImageMaxKb: 2048,
      productVideoMaxMb: 50,
    },
    isLoaded: Boolean(query.data) || query.isError,
    isLoading: query.isLoading,
    isError: query.isError,
  };
};
