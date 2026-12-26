import { Outlet } from 'react-router-dom';
import { AppHeader } from './AppHeader';

/** پوستهٔ عمومی سایت کلینیک — هدر + محتوا. */
export const SiteLayout = () => (
  <div className="flex min-h-screen flex-col bg-surface text-on-surface antialiased">
    <AppHeader />
    <main className="flex-1 pt-16">
      <Outlet />
    </main>
  </div>
);
