import { useEffect, useRef } from 'react';
import { useTranslation } from 'react-i18next';
import { digitsOnly } from '@/core/utils/mobile';

/**
 * ورودی کد تأیید — یک خانه برای هر رقم کد (طول از پاسخ سرور می‌آید).
 *
 * دسترسی‌پذیری: هر خانه `aria-label` مستقل دارد و Enter فرم را ارسال می‌کند؛
 * paste کل کد را یک‌جا پر می‌کند و Backspace در خانهٔ خالی به قبلی می‌رود.
 */
export const OtpInput = ({ value, onChange, onComplete, length = 4, disabled = false }) => {
  const { t } = useTranslation('auth');
  const inputsRef = useRef([]);

  useEffect(() => {
    inputsRef.current[0]?.focus();
  }, []);

  const setDigit = (index, rawValue) => {
    const digit = digitsOnly(rawValue).slice(-1);
    const next = [...value];
    next[index] = digit;
    onChange(next);

    if (digit && index < length - 1) inputsRef.current[index + 1]?.focus();

    /* ⚠️ فقط وقتی همهٔ خانه‌ها پر شدند ارسال خودکار انجام می‌شود؛
       `joined.includes('')` همیشه true است و شرط را بی‌اثر می‌کرد. */
    if (next.every((item) => item)) onComplete?.(next.join(''));
  };

  const handleKeyDown = (index, event) => {
    if (event.key === 'Backspace' && !value[index] && index > 0) {
      inputsRef.current[index - 1]?.focus();
    }

    if (event.key === 'Enter') onComplete?.(value.join(''));
  };

  const handlePaste = (event) => {
    const pasted = digitsOnly(event.clipboardData.getData('text')).slice(0, length);

    if (!pasted) return;

    event.preventDefault();
    const next = Array.from({ length }, (_, index) => pasted[index] ?? '');
    onChange(next);

    if (pasted.length === length) onComplete?.(pasted);
  };

  return (
    <div className="flex w-full items-center justify-center gap-2 sm:gap-3" dir="ltr">
      {value.map((digit, index) => (
        <input
          key={index}
          ref={(element) => { inputsRef.current[index] = element; }}
          type="text"
          inputMode="numeric"
          autoComplete={index === 0 ? 'one-time-code' : 'off'}
          maxLength={1}
          value={digit}
          disabled={disabled}
          onChange={(event) => setDigit(index, event.target.value)}
          onKeyDown={(event) => handleKeyDown(index, event)}
          onPaste={handlePaste}
          aria-label={t('otp.digitAria', { index: index + 1 })}
          className="otp-input w-full min-w-0 max-w-14 h-16 text-center text-headline-md font-bold rounded-2xl bg-surface-container-lowest border-2 border-outline-variant/30 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20 transition-all font-mono disabled:opacity-60"
        />
      ))}
    </div>
  );
};
