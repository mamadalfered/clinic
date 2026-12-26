import { toEnglishDigits } from '@/core/utils/persianNumber';

/** فقط رقم لاتین — ورودی کاربر ممکن است فارسی/عربی یا دارای فاصله باشد. */
export const digitsOnly = (value) => toEnglishDigits(String(value ?? '')).replaceAll(/[^0-9]/g, '');