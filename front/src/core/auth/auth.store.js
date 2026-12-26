import { create } from 'zustand';
import { tokenStorage, userStorage } from '@/core/storage';
import { clearProactiveRefresh } from '@/core/api/http';

/**
 * وضعیت احراز هویت.
 *
 * status:
 *   • loading       → توکن داریم ولی هنوز /auth/me پاسخ نداده
 *   • authenticated → کاربر و مجوزها آماده‌اند
 *   • anonymous     → نشستی وجود ندارد
 *
 * ⚠️ مجوزها از سرور می‌آیند، نه از localStorageِ قدیمی. ذخیرهٔ کاربر فقط
 * برای نمایش سریع اولیه است و bootstrap دوباره از /auth/me می‌خواند.
 */

const storedUser = userStorage.get();

/*
  ⚠️ با وجود توکن، وضعیت همیشه `loading` شروع می‌شود — حتی اگر کاربر
  ذخیره‌شده داریم. کاربرِ ذخیره‌شده فقط برای نمایش سریع است؛ تا پاسخ
  /auth/me هیچ صفحه‌ای با مجوزهای کهنه تصمیم نمی‌گیرد و گاردها لودینگ
  نشان می‌دهند (bootstrap دیگر پیش از رندر منتظر نمی‌ماند).
*/
const initialStatus = tokenStorage.getAccess() ? 'loading' : 'anonymous';

export const useAuthStore = create((set, get) => ({
  user: initialStatus === 'anonymous' ? null : storedUser,
  status: initialStatus,

  setSession({ user, accessToken, refreshToken }) {
    tokenStorage.set({ accessToken, refreshToken });
    userStorage.set(user);
    set({ user, status: 'authenticated' });
  },

  setUser(user) {
    userStorage.set(user);
    set({ user, status: 'authenticated' });
  },

  clearSession() {
    clearProactiveRefresh();
    tokenStorage.clear();
    userStorage.clear();
    set({ user: null, status: 'anonymous' });
  },

  hasPermission(permission) {
    if (!permission) return true;
    return get().user?.permissions?.includes(permission) ?? false;
  },

  hasAnyPermission(permissions = []) {
    if (!permissions.length) return true;
    const owned = get().user?.permissions ?? [];
    return permissions.some((permission) => owned.includes(permission));
  },

  hasRole(role) {
    return get().user?.roles?.includes(role) ?? false;
  },
}));

/** دسترسی خارج از React (مثلاً در http.js یا listenerها). */
export const authActions = {
  setUser: (user) => useAuthStore.getState().setUser(user),
  clear: () => useAuthStore.getState().clearSession(),
  hasPermission: (permission) => useAuthStore.getState().hasPermission(permission),
  hasRole: (role) => useAuthStore.getState().hasRole(role),
};
