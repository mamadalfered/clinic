import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';
import { fileURLToPath, URL } from 'node:url';

/*
  ============================================================================
  Vite — پیکربندی توسعه و ساخت

  نقاط مهم:
    ۱) alias «@» به src اشاره می‌کند تا هیچ importی با ../../.. نوشته نشود.
    ۲) پروکسی /api در توسعه: درخواست‌ها به بک‌اند می‌روند تا مشکل CORS نباشد.
       در تولید، Nginx همین نقش را دارد (front/deploy/nginx.conf).
    ۳) پورت پیش‌فرض 5173 و بک‌اند 7000 — هر دو در .env.example مستند شده‌اند.
  ============================================================================
*/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '');
  const apiTarget = env.VITE_DEV_API_TARGET || 'http://127.0.0.1:7000';

  return {
    plugins: [react(), tailwindcss()],

    resolve: {
      alias: {
        '@': fileURLToPath(new URL('./src', import.meta.url)),
      },
    },

    /*
      ⚠️ PostCSS: پروژه از Tailwind v4 با پلاگین Vite استفاده می‌کند و هیچ
      فایل postcss.config ندارد. این پیکربندی خالی، جست‌وجوی خودکار PostCSS را
      می‌بندد؛ وگرنه Rolldown هنگام ساخت، config گمشده را با خطای JSON متوقف
      می‌کند.
    */
    css: {
      postcss: {},
    },

    server: {
      port: 5173,
      strictPort: false,
      proxy: {
        '/api': {
          target: apiTarget,
          changeOrigin: true,
          // پورت 7000 پیش‌فرض است؛ اگر پروفایل https فعال باشد، secure=false لازم است.
          secure: false,
        },
        // SignalR (WebSocket/SSE) برای صف زنده — ws:true پروکسی WebSocket را فعال می‌کند.
        '/hubs': {
          target: apiTarget,
          changeOrigin: true,
          secure: false,
          ws: true,
        },
      },
    },

    build: {
      sourcemap: false,
      chunkSizeWarningLimit: 900,
      rollupOptions: {
        output: {
          /*
            تقسیم بسته‌ها: کتابخانه‌های سنگین و کم‌تغییر در chunk جدا می‌شوند تا
            کش مرورگر پس از هر تغییر کد برنامه باطل نشود.
            ⚠️ Vite 8 (Rolldown) فقط تابع manualChunks را می‌پذیرد، نه object.
          */
          manualChunks(id) {
            if (!id.includes('node_modules')) return undefined;

            if (
              /node_modules\/(react|react-dom|scheduler|react-router|react-router-dom)\//.test(id)
            ) {
              return 'react';
            }

            if (/node_modules\/(@tanstack|axios)\//.test(id)) return 'query';

            if (/node_modules\/(react-hook-form|zod|@hookform)\//.test(id)) return 'forms';

            return undefined;
          },
        },
      },
    },
  };
});
