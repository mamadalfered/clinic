import { z } from 'zod';
import { isValidE164 } from '@/core/utils/phoneCountries';

/**
 * اسکیمای مراحل ورود.
 *
 * ⚠️ اعتبارسنجی سمت کلاینت فقط برای تجربهٔ کاربر است؛ سرور همان قواعد را
 * مستقل بررسی می‌کند (MobileNumbers).
 * ⚠️ zod پیام را هنگام ساخت اسکیما قفل می‌کند؛ پس اسکیما با `t` همین‌جا ساخته
 * می‌شود و هرگز `t` در سطح ماژول صدا زده نمی‌شود (کلید پیام‌ها در نام‌فضای
 * `auth` → `errors.*`).
 * ⚠️ موبایل حالا E.164 بین‌المللی است (+98912… یا +1202…)؛ ایران همان قاعدهٔ
 * دقیق ۰۹xxxxxxxxx را دارد و مقدار قدیمیِ ملی (09…) هم پذیرفته می‌شود.
 */
export const createMobileStepSchema = (t) =>
  z.object({
    mobile: z
      .string()
      .trim()
      .min(1, t('errors.invalidMobile'))
      .refine(isValidE164, t('errors.invalidMobile')),
  });

/**
 * طول کد از پاسخ سرور می‌آید (`codeLength`)؛ پیش‌فرض ۶ چون بک‌اند
 * `OtpCode.CodeLength = 6` است.
 */
export const createOtpStepSchema = (length = 6, t) =>
  z.object({
    code: z
      .string()
      .trim()
      .regex(new RegExp(`^\\d{${length}}$`), t('errors.otpLength', { length })),
  });

export const createProfileStepSchema = (t) =>
  z.object({
    fullName: z
      .string()
      .trim()
      .min(3, t('errors.fullNameRequired'))
      .max(100, t('errors.fullNameTooLong')),
    roleKey: z.string().trim().min(1, t('errors.roleRequired')),
  });

/** ورود مدیر سامانه با ایمیل/رمز — فقط مسیر بوت‌استرپ. */
export const createPasswordLoginSchema = (t) =>
  z.object({
    email: z.string().trim().email(t('errors.emailInvalid')),
    password: z.string().min(6, t('errors.passwordTooShort')),
  });

/** اولین پیام خطای zod (برای نمایش تک‌خطی بالای فرم). */
export const firstIssue = (result) => result?.error?.issues?.[0]?.message ?? '';
