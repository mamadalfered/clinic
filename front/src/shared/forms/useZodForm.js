import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';

/**
 * پوشش react-hook-form + zod.
 *
 * ⚠️ چرا یک‌جا: اگر هر فرم resolver و mode خودش را تعریف کند، رفتار
 * اعتبارسنجی بین فرم‌ها فرق می‌کند (یکی onBlur، یکی onSubmit) و کاربر
 * گیج می‌شود. mode پیش‌فرض «onTouched» است: خطا بعد از اولین خروج از فیلد.
 */
export const useZodForm = ({ schema, defaultValues, mode = 'onTouched' }) =>
  useForm({
    resolver: zodResolver(schema),
    defaultValues,
    mode,
  });

/** استخراج پیام خطای یک فیلد به‌شکل رشته (یا null). */
export const fieldError = (errors, name) => errors?.[name]?.message ?? null;
