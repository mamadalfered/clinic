/**
 * فیلتر متنی ساده و قابل‌تست برای فهرست‌ها (جستجوی زنده).
 * بی‌حساس به بزرگی/کوچکی و فاصله‌های اضافی؛ روی چند فیلد رشته‌ای تطبیق می‌دهد.
 */
export const normalizeText = (value) =>
  String(value ?? '')
    .trim()
    .toLocaleLowerCase('fa-IR');

/**
 * @param item آبجکت ردیف
 * @param fields کلیدهایی که در جستجو دخالت دارند
 * @param query عبارت جستجو (خالی ⇒ همه)
 */
export const matchesQuery = (item, fields, query) => {
  const q = normalizeText(query);
  if (!q) return true;
  if (!item) return false;
  return fields.some((field) => normalizeText(item[field]).includes(q));
};

/** فیلتر یک آرایه با matchesQuery. */
export const filterByQuery = (rows, fields, query) =>
  (rows ?? []).filter((row) => matchesQuery(row, fields, query));
