import { cn } from '@/core/utils/cn';

/** ورودی جستجو با آیکون و پاک‌کردن — ظاهر یکدست برای همهٔ فهرست‌ها. */
export const SearchInput = ({ value, onChange, placeholder, className }) => (
  <div className={cn('relative flex items-center', className)}>
    <span className="material-symbols-outlined pointer-events-none absolute start-3 text-[20px] text-fg-subtle" aria-hidden="true">
      search
    </span>
    <input
      type="search"
      value={value}
      onChange={(event) => onChange(event.target.value)}
      placeholder={placeholder}
      className="h-11 w-full rounded-xl border border-outline-variant/60 bg-surface-container-lowest ps-10 pe-9 text-sm text-fg outline-none transition-colors placeholder:text-fg-subtle focus:border-primary"
    />
    {value && (
      <button
        type="button"
        onClick={() => onChange('')}
        aria-label="پاک‌کردن جستجو"
        className="absolute end-2 flex h-7 w-7 items-center justify-center rounded-lg text-fg-subtle hover:bg-surface-2 hover:text-fg"
      >
        <span className="material-symbols-outlined text-[18px]">close</span>
      </button>
    )}
  </div>
);
