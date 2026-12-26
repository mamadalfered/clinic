import { create } from 'zustand';
import { STORAGE_KEYS } from '@/config/env';
import { storage } from '@/core/storage';

/**
 * تم روشن/تاریک — با احترام به تنظیم سیستم‌عامل.
 *
 * ⚠️ تم روی <html data-theme="..."> اعمال می‌شود، نه روی <body>؛ چون
 * توکن‌های CSS در :root و [data-theme="dark"] تعریف شده‌اند و رنگ
 * scrollbar/انتخاب متن هم باید عوض شود.
 */

export const THEMES = ['light', 'dark', 'system'];
export const ACCENTS = ['indigo', 'teal'];

const systemPrefersDark = () =>
  typeof window !== 'undefined' &&
  window.matchMedia?.('(prefers-color-scheme: dark)').matches;

export const resolveTheme = (mode) => (mode === 'system' ? (systemPrefersDark() ? 'dark' : 'light') : mode);

export const applyTheme = (mode) => {
  const resolved = resolveTheme(mode);
  document.documentElement.dataset.theme = resolved;
  document.documentElement.style.colorScheme = resolved;
  return resolved;
};

export const applyAccent = (accent) => {
  if (!accent || accent === 'indigo') {
    delete document.documentElement.dataset.accent;
    return;
  }
  document.documentElement.dataset.accent = accent;
};

const storedTheme = storage.get(STORAGE_KEYS.theme) || 'system';
const storedAccent = storage.get(STORAGE_KEYS.accent) || 'indigo';

export const useThemeStore = create((set, get) => ({
  theme: THEMES.includes(storedTheme) ? storedTheme : 'system',
  accent: ACCENTS.includes(storedAccent) ? storedAccent : 'indigo',
  resolved: resolveTheme(storedTheme),

  setTheme(mode) {
    if (!THEMES.includes(mode)) return;

    storage.set(STORAGE_KEYS.theme, mode);
    const resolved = applyTheme(mode);

    set({ theme: mode, resolved });
  },

  setAccent(accent) {
    if (!ACCENTS.includes(accent)) return;

    storage.set(STORAGE_KEYS.accent, accent);
    applyAccent(accent);
    set({ accent });
  },

  /** جابه‌جایی سریع: اگر تم سیستم است، بر اساس ظاهر فعلی تصمیم می‌گیرد. */
  toggle() {
    const current = get().resolved;
    get().setTheme(current === 'dark' ? 'light' : 'dark');
  },
}));

/** پیش از اولین رندر فراخوانی می‌شود تا پرش ناگهانی تم (FOUC) رخ ندهد. */
export const initTheme = () => {
  const state = useThemeStore.getState();

  applyTheme(state.theme);
  applyAccent(state.accent);

  if (typeof window === 'undefined' || !window.matchMedia) return;

  const media = window.matchMedia('(prefers-color-scheme: dark)');
  const onChange = () => {
    if (useThemeStore.getState().theme === 'system') {
      const resolved = applyTheme('system');
      useThemeStore.setState({ resolved });
    }
  };

  media.addEventListener?.('change', onChange);
};
