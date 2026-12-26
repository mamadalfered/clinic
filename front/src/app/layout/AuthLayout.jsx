import { Outlet } from 'react-router-dom';
import { AppHeader } from './AppHeader';

/** پوستهٔ صفحه‌های ورود — هدر با دکمهٔ بستن، بدون نوبار پایین. */
export const AuthLayout = () => (
  <div className="flex min-h-screen flex-col bg-surface text-on-surface antialiased">
    <AppHeader variant="auth" />
    <main className="flex flex-1 flex-col bg-surface pb-8 pt-20">
      <Outlet />
    </main>
  </div>
);
