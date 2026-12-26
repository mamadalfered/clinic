import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';
import { fileURLToPath, URL } from 'node:url';

/*
  پیکربندی تست واحد فرانت (vitest + jsdom + Testing Library).

  ⚠️ جدا از vite.config.js نگه داشته شد تا `npm run build` و گاردها تحت تأثیر
  قرار نگیرند. فقط alias «@» و محیط jsdom اینجا تعریف می‌شود.
*/
export default defineConfig({
  plugins: [react()],
  esbuild: {
    // رانتیم خودکار JSX تا فایل‌های بدون `import React` در jsdom هم کامپایل شوند.
    jsx: 'automatic',
  },
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  test: {
    environment: 'jsdom',
    globals: false,
    setupFiles: ['./tests/setup.js'],
    include: ['tests/**/*.test.{js,jsx}'],
    css: false,
  },
});
