import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { useAuth } from '@/core/auth/useAuth';
import { homeForRoles } from '@/core/access/roles';

export const FullPageLoader = () => {
  const { t } = useTranslation('shell');

  return (
    <div className="flex min-h-dvh items-center justify-center bg-canvas text-fg-muted">
      <div className="flex flex-col items-center gap-3">
        <img
          src="/assets/logo.svg"
          alt={t('pageLoader.logoAlt')}
          width="120"
          height="120"
          className="h-28 w-28 drop-shadow-[0_14px_28px_rgba(47,90,110,0.25)]"
        />
        <p className="text-base font-bold text-primary">کلینیک سلامت</p>
        <p className="text-xs">{t('guards.preparingSession')}</p>
      </div>
    </div>
  );
};

/**
 * مسیرهای محافظت‌شده.
 *
 * ⚠️ تا وقتی وضعیت «loading» است، هیچ‌چیز ریدایرکت نمی‌شود؛ وگرنه کاربرِ
 * معتبر یک لحظه صفحهٔ ورود را می‌بیند (پرش آزاردهنده).
 *
 * ⚠️ مسیر فعلی در state ذخیره می‌شود تا پس از ورود به همان صفحه برگردد.
 */
export const RequireAuth = ({ children }) => {
  const { isAuthenticated, isLoading } = useAuth();
  const location = useLocation();

  if (isLoading) return <FullPageLoader />;

  if (!isAuthenticated) {
    return <Navigate to="/login" replace state={{ from: location }} />;
  }

  return children ?? <Outlet />;
};

/**
 * محافظ مجوز.
 * ⚠️ این فقط UX است؛ سرور همان مجوز را مستقل بررسی می‌کند.
 */
export const RequirePermission = ({ permission, anyOf, children }) => {
  const { isAuthenticated, isLoading, hasPermission, hasAnyPermission } = useAuth();

  if (isLoading) return <FullPageLoader />;

  if (!isAuthenticated) return <Navigate to="/login" replace />;

  const allowed = anyOf?.length ? hasAnyPermission(anyOf) : hasPermission(permission);

  if (!allowed) return <Navigate to="/forbidden" replace />;

  return children ?? <Outlet />;
};

/**
 * مسیر مهمان: کاربر واردشده نباید صفحهٔ ورود را ببیند — به خانهٔ نقشش می‌رود
 * (پرسنل → پنل کلینیک، بیمار → «نوبت‌های من»).
 */
export const GuestOnly = ({ children }) => {
  const { isAuthenticated, isLoading, hasPermission, hasRole } = useAuth();

  if (isLoading) return <FullPageLoader />;
  if (isAuthenticated) return <Navigate to={homeForRoles(hasPermission, hasRole)} replace />;

  return children;
};

/**
 * محافظ نقش — پنل هر نقش فقط برای همان نقش باز است.
 *
 * ⚠️ این هم فقط UX است؛ مجوز واقعی سمت سرور بررسی می‌شود. هدف این‌جاست که
 * کاربرِ نقش دیگر، پوسته و کوئری‌های پنل غریبه را رندر نکند (نه امنیت).
 * ⚠️ `/forbidden` مسیر مستقل ندارد؛ به‌جای ریدایرکت، همان‌جا پیام می‌دهیم تا
 * کاربر به ۴۰۴ نیفتد.
 */
export const RequireRole = ({ roles = [], children }) => {
  const { isAuthenticated, isLoading, roles: userRoles } = useAuth();
  const { t } = useTranslation('shell');

  if (isLoading) return <FullPageLoader />;
  if (!isAuthenticated) return <Navigate to="/login" replace />;

  const allowed = roles.some((role) => userRoles.includes(role));

  if (!allowed) {
    return (
      <section className="px-4 py-10">
        <div className="mx-auto flex max-w-lg flex-col items-center gap-3 rounded-2xl border border-error/20 bg-error/5 p-6 text-center">
          <span className="material-symbols-outlined text-[40px] text-error">block</span>
          <p className="text-base font-bold text-on-surface">{t('guards.roleTitle')}</p>
          <p className="text-sm text-on-surface-variant">{t('guards.roleBody')}</p>
        </div>
      </section>
    );
  }

  return children ?? <Outlet />;
};
