import { lazy, Suspense, useEffect } from 'react';
import { Navigate, Route, Routes, useLocation } from 'react-router-dom';
import { PageLoader } from '@/app/PageLoader';
import { GuestOnly, RequireAuth, RequirePermission } from '@/app/guards/RouteGuards';
import { PERMISSIONS } from '@/core/access/permissions';
import { AuthLayout } from '@/app/layout/AuthLayout';
import { PanelLayout } from '@/app/layout/PanelLayout';
import { SiteLayout } from '@/app/layout/SiteLayout';

/*
  نقشهٔ مسیرهای کلینیک
  --------------------
    • `/` → خانهٔ بیمار (`/home`): معرفی + رزرو + پیگیری. (مسیر پیش‌فرض عمومی)
    • `/book` رزرو آنلاین بدون ورود، `/me` نوبت‌های بیمار، `/board` نمایشگر سالن.
    • `/login` ورود پرسنل (OTP) → پس از تأیید: پرسنل به پنل، بیمار به `/me`.
    • `/admin-login` ورود مدیر با ایمیل/رمز.
    • `/clinic/*` پنل پذیرش با مجوز `care.read`.
    • مسیر ناشناخته → صفحهٔ ۴۰۴.
*/

const CareHomePage = lazy(() => import('@/features/care/pages/CareHomePage'));
const BookPage = lazy(() => import('@/features/care/pages/BookPage'));
const NotFoundPage = lazy(() => import('@/features/care/pages/NotFoundPage'));
const TermsPage = lazy(() => import('@/features/care/pages/TermsPage'));
const PrivacyPage = lazy(() => import('@/features/care/pages/PrivacyPage'));
const ForbiddenPage = lazy(() => import('@/features/care/pages/ForbiddenPage'));
const LoginPage = lazy(() => import('@/features/auth/pages/LoginPage'));
const AdminLoginPage = lazy(() => import('@/features/auth/pages/AdminLoginPage'));
const CareAppointmentsPage = lazy(() => import('@/features/care/pages/CareAppointmentsPage'));
const CarePatientsPage = lazy(() => import('@/features/care/pages/CarePatientsPage'));
const CareDoctorsPage = lazy(() => import('@/features/care/pages/CareDoctorsPage'));
const CareQueuePage = lazy(() => import('@/features/care/pages/CareQueuePage'));
const BillingPage = lazy(() => import('@/features/care/pages/BillingPage'));
const BoardPage = lazy(() => import('@/features/care/pages/BoardPage'));
const MyAppointmentsPage = lazy(() => import('@/features/care/pages/MyAppointmentsPage'));
const DoctorQueuePage = lazy(() => import('@/features/care/pages/DoctorQueuePage'));
const ReportsPage = lazy(() => import('@/features/care/pages/ReportsPage'));
const SpecialtiesPage = lazy(() => import('@/features/care/pages/SpecialtiesPage'));
const WaitlistPage = lazy(() => import('@/features/care/pages/WaitlistPage'));
const InventoryPage = lazy(() => import('@/features/care/pages/InventoryPage'));

export const AppRouter = () => {
  const location = useLocation();

  useEffect(() => {
    if (location.hash) return;
    window.scrollTo({ top: 0, left: 0, behavior: 'instant' });
  }, [location.pathname, location.hash]);

  return (
    <Suspense fallback={<PageLoader />}>
      <Routes>
        <Route element={<AuthLayout />}>
          <Route path="login" element={<GuestOnly><LoginPage /></GuestOnly>} />
          <Route path="admin-login" element={<GuestOnly><AdminLoginPage /></GuestOnly>} />
        </Route>

        <Route index element={<Navigate to="/home" replace />} />

        {/* پنل پزشک — چیدمان تمام‌صفحهٔ مستقل (بیرون از پوستهٔ سایت/پنل منشی). */}
        <Route path="doctor" element={<RequireAuth><DoctorQueuePage /></RequireAuth>} />

        <Route element={<SiteLayout />}>
          <Route path="home" element={<CareHomePage />} />
          <Route path="book" element={<BookPage />} />
          <Route path="board" element={<BoardPage />} />
          <Route path="me" element={<RequireAuth><MyAppointmentsPage /></RequireAuth>} />
          <Route path="terms" element={<TermsPage />} />
          <Route path="privacy" element={<PrivacyPage />} />
          <Route path="forbidden" element={<ForbiddenPage />} />
          <Route path="404" element={<NotFoundPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>

        <Route
          path="/clinic"
          element={
            <RequirePermission permission={PERMISSIONS.CARE_READ}>
              <PanelLayout panelKey="clinic" />
            </RequirePermission>
          }
        >
          <Route index element={<Navigate to="appointments" replace />} />
          <Route path="appointments" element={<CareAppointmentsPage />} />
          <Route path="patients" element={<CarePatientsPage />} />
          <Route path="doctors" element={<CareDoctorsPage />} />
          <Route path="queue" element={<CareQueuePage />} />
            <Route path="billing" element={<RequirePermission permission={PERMISSIONS.BILLING_READ}><BillingPage /></RequirePermission>} />
            <Route path="reports" element={<RequirePermission permission={PERMISSIONS.REPORTS_READ}><ReportsPage /></RequirePermission>} />
            <Route path="specialties" element={<RequirePermission permission={PERMISSIONS.SPECIALTIES_MANAGE}><SpecialtiesPage /></RequirePermission>} />
          <Route path="waitlist" element={<WaitlistPage />} />
          <Route path="inventory" element={<RequirePermission permission={PERMISSIONS.INVENTORY_READ}><InventoryPage /></RequirePermission>} />
        </Route>
      </Routes>
    </Suspense>
  );
};
