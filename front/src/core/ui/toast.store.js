import { create } from 'zustand';

/**
 * اعلان‌های کوتاه (Toast).
 *
 * ⚠️ حداکثر ۴ اعلان هم‌زمان: اگر خطای شبکه بیفتد و ۱۰ درخواست شکست بخورد،
 * صفحه با انبوهی از Toast پوشیده می‌شود و کاربر پیام اصلی را نمی‌بیند.
 */

const MAX_VISIBLE = 4;
let nextId = 1;

export const useToastStore = create((set, get) => ({
  toasts: [],

  push({ type = 'info', message, title, duration = 4000 }) {
    const id = nextId++;

    set((state) => ({
      toasts: [...state.toasts, { id, type, message, title }].slice(-MAX_VISIBLE),
    }));

    if (duration > 0) {
      window.setTimeout(() => get().dismiss(id), duration);
    }

    return id;
  },

  dismiss(id) {
    set((state) => ({ toasts: state.toasts.filter((toast) => toast.id !== id) }));
  },

  clear() {
    set({ toasts: [] });
  },
}));

export const toast = {
  success: (message, options = {}) =>
    useToastStore.getState().push({ type: 'success', message, ...options }),
  error: (message, options = {}) =>
    useToastStore.getState().push({ type: 'error', message, duration: 6000, ...options }),
  warning: (message, options = {}) =>
    useToastStore.getState().push({ type: 'warning', message, ...options }),
  info: (message, options = {}) =>
    useToastStore.getState().push({ type: 'info', message, ...options }),
  dismiss: (id) => useToastStore.getState().dismiss(id),
};
