import { api, scheduleFromStoredToken } from '@/core/api/http';
import { tokenStorage } from '@/core/storage';
import { useAuthStore } from '@/core/auth/auth.store';

/**
 * هم‌ترازسازی نشست ذخیره‌شده با سرور، پیش از اولین رندر.
 *
 * <para>
 * ⚠️ چرا پیش از رندر و نه در useEffect: اگر بعد از رندر اجرا شود، اولین
 * صفحه با مجوزهای کهنهٔ localStorage ساخته می‌شود و کاربر یک لحظه «دسترسی
 * ندارید» می‌بیند و بعد صفحه درست می‌شود.
 * </para>
 *
 * <para>
 * ⚠️ این تابع هرگز reject نمی‌شود؛ در حالت آفلاین یا توکن منقضی، برنامه باید
 * بالا بیاید و صفحهٔ ورود را نشان دهد.
 * </para>
 */
export const bootstrapSession = async () => {
  const state = useAuthStore.getState();

  if (!tokenStorage.getAccess()) {
    if (state.status !== 'anonymous') state.clearSession();
    return;
  }

  try {
    const user = await api.get('/auth/me');
    state.setUser(user);
    scheduleFromStoredToken();
  } catch (error) {
    /* خطای شبکه/سرور نباید نشست را پاک کند؛ فقط خطای احراز هویت. */
    if (error?.status === 401 || String(error?.code ?? '').startsWith('AUTH_')) {
      state.clearSession();
    } else {
      if (state.user) state.setUser(state.user);
    }
  }
};
