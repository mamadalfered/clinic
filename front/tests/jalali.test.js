import { describe, it, expect } from 'vitest';
import {
  gregorianToJalali,
  gregorianToJalaliString,
  isJalaliString,
  isIsoDate,
  jalaliToGregorian,
  normalizeJalali,
  toEnglishDigits,
  toPersianDigits,
} from '@/core/utils/jalali';

describe('jalali — تبدیل تقویم شمسی (نگهبان خواستهٔ «تقویم فارسی»)', () => {
  it('نوروز ۱۴۰۳ برابر ۲۰۲۴-۰۳-۲۰ است', () => {
    const converted = gregorianToJalali(new Date(Date.UTC(2024, 2, 20)));
    expect(converted).toEqual({ jy: 1403, jm: 1, jd: 1 });
  });

  it('رفت‌وبرگشت تاریخ: Date → رشتهٔ شمسی → Date همان روز UTC', () => {
    const original = new Date(Date.UTC(2026, 11, 14, 0, 0, 0));
    const jalali = gregorianToJalaliString(original);
    const back = jalaliToGregorian(jalali);
    expect(back).not.toBeNull();
    expect(back.getUTCFullYear()).toEqual(original.getUTCFullYear());
    expect(back.getUTCMonth()).toEqual(original.getUTCMonth());
    expect(back.getUTCDate()).toEqual(original.getUTCDate());
  });

  it('رفت‌وبرگشت رشته: شمسی → Date → شمسی یکسان', () => {
    const jalali = '1403/06/15';
    const greg = jalaliToGregorian(jalali);
    expect(greg).not.toBeNull();
    expect(gregorianToJalaliString(greg)).toEqual(jalali);
  });

  it('برچسب زمان (withTime) ساعت UTC را حفظ می‌کند', () => {
    const withTime = gregorianToJalaliString(new Date(Date.UTC(2026, 11, 14, 13, 30, 0)), true);
    // ۲۰۲۶-۱۲-۱۴ در تقویم جلالی سال ۱۴۰۵ است؛ ساعت باید دست‌نخورده بماند.
    expect(withTime).toMatch(/^14\d\d\/\d{2}\/\d{2} 13:30$/);
  });

  it('ورودی نامعتبر تاریخ را null می‌دهد (نه استثنا)', () => {
    expect(gregorianToJalali(new Date('not-a-date'))).toBeNull();
    expect(jalaliToGregorian('xyz')).toBeNull();
    expect(jalaliToGregorian('')).toBeNull();
  });

  it('isJalaliString ارقام فارسی و جداکننده / و - را می‌پذیرد', () => {
    expect(isJalaliString('1403/06/15')).toBe(true);
    expect(isJalaliString('۱۴۰۳/۰۶/۱۵')).toBe(true);
    expect(isJalaliString('1403-06-15')).toBe(true);
    expect(isJalaliString('hello')).toBe(false);
    expect(isJalaliString('')).toBe(false);
  });

  it('normalizeJalali ارقام را به لاتین و ماه/روز را دو رقمی می‌کند', () => {
    expect(normalizeJalali('۱۴۰۳/۶/۵')).toBe('1403/06/05');
  });

  it('تبدیل ارقام فارسی/لاتین دوطرفه', () => {
    expect(toPersianDigits('2026')).toBe('۲۰۲۶');
    expect(toEnglishDigits('۱۴۰۳')).toBe('1403');
  });

  it('isIsoDate پیشوند میلادی را تشخیص می‌دهد', () => {
    expect(isIsoDate('2026-12-14T10:00:00Z')).toBe(true);
    expect(isIsoDate('1403/06/15')).toBe(false);
  });
});
