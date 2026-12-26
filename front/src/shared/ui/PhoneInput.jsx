import { useEffect, useId, useMemo, useRef, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { cn } from '@/core/utils/cn';
import { digitsOnly } from '@/core/utils/mobile';
import {
  COUNTRY_ISOS,
  DEFAULT_COUNTRY,
  buildE164,
  countryFlag,
  countryName,
  dialCode,
  exampleNational,
  isKnownCountry,
  parseE164,
} from '@/core/utils/phoneCountries';
import { setStoredCountry } from '@/core/auth/phoneCountry';
import { isRtl } from '@/core/i18n/languages';
import { useDefaultCountry } from '@/shared/hooks/useDefaultCountry';
import { useSiteConfig } from '@/shared/hooks/useSiteConfig';

/**
 * ورودی موبایل بین‌المللی: انتخاب کشور/پیش‌شماره + شمارهٔ ملی.
 *
 * خروجی `onChange` همیشه E.164 است (مثل +989123456789)؛ سرور مستقل اعتبارسنجی
 * می‌کند. کشور پیش‌فرض لایه‌ای حدس زده می‌شود (انتخاب قبلی → IP → زبان → ایران)
 * ولی کاربر آزاد است آن را عوض کند؛ انتخاب در localStorage می‌ماند.
 *
 * ⚠️ نام کشور از `Intl.DisplayNames` زبان فعال می‌آید و پرچم از emoji؛ هیچ
 * رشتهٔ فارسی/انگلیسیِ ثابتی این‌جا نیست (docs/I18N.md).
 *
 * @param {string}   defaultValue   مقدار اولیهٔ E.164 (فقط هنگام mount).
 * @param {Function} onChange       با رشتهٔ E.164 (یا '' اگر خالی) صدا زده می‌شود.
 * @param {string}   defaultCountry ISO پیش‌فرضِ صریح (بر حدس IP اولویت دارد).
 */
export const PhoneInput = ({
  defaultValue = '',
  onChange,
  defaultCountry,
  id,
  placeholder,
  disabled = false,
  invalid = false,
  className,
  inputClassName,
  inputProps,
  'aria-label': ariaLabel,
}) => {
  const { t, i18n } = useTranslation('common');
  const lang = i18n.language;
  const autoId = useId();
  const inputId = id ?? `${autoId}-number`;
  const listboxId = `${autoId}-countries`;

  const guessed = useDefaultCountry();
  const { countries: allowedCountries } = useSiteConfig();
  const resolved = isKnownCountry(defaultCountry) ? defaultCountry : guessed;
  const resolvedDefault =
    !allowedCountries.length || allowedCountries.includes(resolved)
      ? resolved
      : allowedCountries[0];
  const seeded = parseE164(defaultValue);

  const [country, setCountry] = useState(() => seeded?.iso ?? resolvedDefault ?? DEFAULT_COUNTRY);
  const [national, setNational] = useState(() => seeded?.national ?? '');
  const [open, setOpen] = useState(false);
  const [search, setSearch] = useState('');

  const touched = useRef(false);
  const containerRef = useRef(null);
  const searchRef = useRef(null);
  const inputRef = useRef(null);
  const listRef = useRef(null);

  /* تا وقتی کاربر دست نزده و مقدار اولیه‌ای نیست، کشور از حدسِ تازه پیروی کند
     (مثلاً وقتی پاسخ /geo-country بعد از mount می‌رسد). */
  useEffect(() => {
    if (!touched.current && !defaultValue) setCountry(resolvedDefault ?? DEFAULT_COUNTRY);
  }, [resolvedDefault, defaultValue]);

  /* بستن با کلیک بیرون یا Escape + فوکوس روی جست‌وجو هنگام باز شدن. */
  useEffect(() => {
    if (!open) return undefined;

    const onPointerDown = (event) => {
      if (containerRef.current && !containerRef.current.contains(event.target)) setOpen(false);
    };
    const onKeyDown = (event) => {
      if (event.key === 'Escape') {
        setOpen(false);
        inputRef.current?.focus();
      }
    };

    document.addEventListener('mousedown', onPointerDown);
    document.addEventListener('keydown', onKeyDown);
    searchRef.current?.focus();

    return () => {
      document.removeEventListener('mousedown', onPointerDown);
      document.removeEventListener('keydown', onKeyDown);
    };
  }, [open]);

  const allowedKey = allowedCountries.join('|');

  const countries = useMemo(() => {
    const query = search.trim().toLowerCase();
    const queryDigits = digitsOnly(query);
    const allowed = allowedKey ? new Set(allowedKey.split('|')) : null;

    const list = COUNTRY_ISOS
      .filter((iso) => !allowed || allowed.has(iso))
      .map((iso) => ({
        iso,
        flag: countryFlag(iso),
        dial: dialCode(iso),
        name: countryName(iso, lang),
      })).sort((a, b) => a.name.localeCompare(b.name, lang));

    if (!query) return list;

    return list.filter(
      (item) =>
        item.name.toLowerCase().includes(query) ||
        item.iso.toLowerCase().includes(query) ||
        (queryDigits && item.dial.includes(queryDigits)),
    );
  }, [search, lang, allowedKey]);

  const emit = (iso, value) => onChange?.(buildE164(iso, value));

  const handleNationalChange = (event) => {
    touched.current = true;
    const digits = digitsOnly(event.target.value);
    setNational(digits);
    emit(country, digits);
  };

  const selectCountry = (iso) => {
    touched.current = true;
    setCountry(iso);
    setStoredCountry(iso);
    setOpen(false);
    setSearch('');
    emit(iso, national);
    inputRef.current?.focus();
  };

  const focusOption = (event, direction) => {
    event.preventDefault();
    const options = Array.from(listRef.current?.querySelectorAll('[role="option"]') ?? []);
    if (!options.length) return;
    const index = options.indexOf(document.activeElement);
    const next = index + direction;
    if (next < 0) searchRef.current?.focus();
    else options[Math.min(next, options.length - 1)]?.focus();
  };

  const listDir = isRtl(lang) ? 'rtl' : 'ltr';

  return (
    <div
      ref={containerRef}
      dir="ltr"
      className={cn(
        'relative flex items-stretch rounded-lg border border-border-strong bg-surface',
        'transition-colors focus-within:border-primary focus-within:ring-2 focus-within:ring-primary/15',
        invalid && 'border-danger focus-within:border-danger focus-within:ring-danger/20',
        disabled && 'cursor-not-allowed bg-surface-2 opacity-70',
        className,
      )}
    >
      <button
        type="button"
        disabled={disabled}
        onClick={() => setOpen((value) => !value)}
        aria-haspopup="listbox"
        aria-expanded={open}
        aria-controls={listboxId}
        aria-label={t('phone.selectCountry')}
        className={cn(
          'flex shrink-0 items-center gap-1.5 rounded-s-lg border-e border-border-strong px-3',
          'text-fg outline-none hover:bg-surface-2 focus-visible:bg-surface-2',
          'disabled:cursor-not-allowed',
        )}
      >
        <span aria-hidden="true" className="text-lg leading-none">{countryFlag(country)}</span>
        <span dir="ltr" className="text-sm font-medium tabular-nums">+{dialCode(country)}</span>
        <span aria-hidden="true" className="material-symbols-outlined text-[18px] text-fg-muted">
          arrow_drop_down
        </span>
      </button>

      <input
        ref={inputRef}
        id={inputId}
        type="tel"
        dir="ltr"
        inputMode="numeric"
        autoComplete="tel-national"
        maxLength={16}
        disabled={disabled}
        placeholder={placeholder ?? (exampleNational(country) || t('phone.numberPlaceholder'))}
        value={national}
        onChange={handleNationalChange}
        aria-invalid={invalid || undefined}
        aria-label={ariaLabel ?? t('phone.numberLabel')}
        className={cn(
          'min-w-0 flex-1 bg-transparent px-3 py-2 text-sm text-fg outline-none',
          'placeholder:text-fg-subtle disabled:cursor-not-allowed',
          inputClassName,
        )}
        {...inputProps}
      />

      {open && (
        <div
          dir={listDir}
          className={cn(
            'absolute top-full z-50 mt-1 w-72 overflow-hidden rounded-lg border border-border-strong',
            'bg-surface shadow-lg left-0',
          )}
        >
          <div className="border-b border-border-strong p-2">
            <input
              ref={searchRef}
              type="search"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              onKeyDown={(event) => event.key === 'ArrowDown' && focusOption(event, 1)}
              placeholder={t('phone.searchCountry')}
              aria-label={t('phone.searchCountry')}
              className="w-full rounded-md border border-border-strong bg-surface px-3 py-1.5 text-sm text-fg outline-none placeholder:text-fg-subtle focus:border-primary"
            />
          </div>

          <div
            ref={listRef}
            id={listboxId}
            role="listbox"
            aria-label={t('phone.countryList')}
            className="max-h-64 overflow-y-auto p-1"
          >
            {countries.length === 0 ? (
              <p className="px-3 py-6 text-center text-sm text-fg-subtle">{t('phone.noCountry')}</p>
            ) : (
              countries.map((item) => (
                <button
                  key={item.iso}
                  type="button"
                  role="option"
                  aria-selected={item.iso === country}
                  onClick={() => selectCountry(item.iso)}
                  onKeyDown={(event) => {
                    if (event.key === 'ArrowDown') focusOption(event, 1);
                    else if (event.key === 'ArrowUp') focusOption(event, -1);
                  }}
                  className={cn(
                    'flex w-full items-center gap-2 rounded-md px-2 py-1.5 text-start text-sm outline-none',
                    'hover:bg-surface-2 focus-visible:bg-surface-2',
                    item.iso === country ? 'bg-primary-soft text-primary-soft-fg' : 'text-fg',
                  )}
                >
                  <span aria-hidden="true" className="text-base leading-none">{item.flag}</span>
                  <span className="flex-1 truncate">{item.name}</span>
                  <span dir="ltr" className="shrink-0 tabular-nums text-fg-muted">+{item.dial}</span>
                </button>
              ))
            )}
          </div>
        </div>
      )}
    </div>
  );
};

export default PhoneInput;