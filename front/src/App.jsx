import { AppProviders } from '@/app/providers/AppProviders';
import { AppRouter } from '@/app/router/AppRouter';

/**
 * ریشهٔ برنامه — فقط ترکیب Providerها و مسیریابی.
 * هر منطق دیگری باید در feature مربوط به خودش باشد.
 */
const App = () => (
  <AppProviders>
    <AppRouter />
  </AppProviders>
);

export default App;
