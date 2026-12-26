import React from 'react';
import { createRoot } from 'react-dom/client';
import '@/index.css';
import App from '@/App';
import { initTheme } from '@/core/theme/theme.store';
import { initI18n } from '@/core/i18n';
import { bootstrapSession } from '@/core/auth/bootstrap';

/*
  ⚠️ ترتیب راه‌اندازی:
    ۱) تم پیش از رندر اعمال می‌شود تا پرش رنگ (FOUC) رخ ندهد.
    ۲) فقط نام‌فضاهای راه‌انداز زبان (`BOOT_NAMESPACES`) پیش از رندر
       بارگذاری می‌شوند تا نه کلید خام دیده شود نه ۲۶ فایل × زبان منتظر
       بماند؛ شکست آن نباید صفحه را سفید کند.
    ۳) هم‌ترازی نشست با /auth/me پس از رندر و بدون انتظار شروع می‌شود.
       با وجود توکن، وضعیت تا پاسخ سرور `loading` است و گاردها چیزی
       ریدایرکت نمی‌کنند؛ پس رندر زودتر تصمیمی با مجوزهای کهنه نمی‌گیرد.
       اگر سرور در دسترس نباشد، برنامه با صفحهٔ ورود بالا می‌آید
       (bootstrap هرگز reject نمی‌شود).
*/
initTheme();

const container = document.getElementById('root');
const root = createRoot(container);

const start = async () => {
  try {
    await initI18n();
  } catch (error) {
    // زبان نباید مانع بالا آمدن برنامه شود؛ کلید خام بهتر از صفحهٔ سفید است.
    console.error('[i18n] initialization failed', error);
  }

  // عمداً await نمی‌شود؛ bootstrap خودش هم خطا را می‌گیرد و هرگز reject نمی‌شود.
  void bootstrapSession().catch((error) => {
    console.error('[auth] session bootstrap failed', error);
  });

  root.render(
    <React.StrictMode>
      <App />
    </React.StrictMode>,
  );
};

start();
