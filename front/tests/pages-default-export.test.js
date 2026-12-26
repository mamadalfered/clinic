import { describe, it, expect } from 'vitest';
import { readFileSync, existsSync } from 'node:fs';
import path from 'node:path';

/* هر صفحه‌ای که در AppRouter با `lazy(() => import(...))` بارگذاری می‌شود باید
   `export default` داشته باشد؛ وگرنه React.lazy در رندر «Element type is invalid»
   می‌دهد و صفحه کرش می‌کند (همان باگی که ReportsPage داشت). این تست کل این
   دسته خطا را برای همیشه قفل می‌کند. */
const SRC = path.resolve(import.meta.dirname, '../src');
const router = readFileSync(path.join(SRC, 'app/router/AppRouter.jsx'), 'utf8');

const targets = [...router.matchAll(/import\(\s*'([^']+)'\s*\)/g)].map((m) => m[1]);

const resolveModule = (spec) => {
  const rel = spec.replace(/^@\//, '');
  const base = path.join(SRC, rel);
  for (const candidate of [base, `${base}.jsx`, `${base}.js`, path.join(base, 'index.jsx'), path.join(base, 'index.js')]) {
    if (existsSync(candidate)) return candidate;
  }
  return null;
};

describe('lazy pages expose a default export', () => {
  it('finds lazy imports in the router', () => {
    expect(targets.length).toBeGreaterThan(0);
  });

  targets.forEach((spec) => {
    it(`${spec} has export default`, () => {
      const file = resolveModule(spec);
      expect(file, `module file not found for ${spec}`).toBeTruthy();
      const source = readFileSync(file, 'utf8');
      expect(source).toMatch(/export\s+default/);
    });
  });
});
