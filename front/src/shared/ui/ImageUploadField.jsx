import { useId, useState } from 'react';
import { useTranslation } from 'react-i18next';
import { filesApi } from '@/core/api/filesApi';
import { toast } from '@/core/ui/toast.store';
import { Field } from './Field';

export const ImageUploadHint = ({
  maxKb,
  width,
  height,
  formats = 'JPG, PNG, WebP',
  className = '',
}) => {
  const { t } = useTranslation('common');

  return (
    <div className={`flex flex-wrap items-center gap-x-3 gap-y-1 rounded-xl border border-outline-variant/30 bg-surface-container-low px-3 py-2 text-label-sm text-on-surface-variant ${className}`}>
      <span className="inline-flex items-center gap-1">
        <span className="material-symbols-outlined text-[16px] text-primary">image</span>
        {t('ui.imageUpload.formats', { formats })}
      </span>
      {maxKb ? (
        <span className="inline-flex items-center gap-1">
          <span className="material-symbols-outlined text-[16px] text-primary">scale</span>
          {t('ui.imageUpload.maxSize', { size: maxKb })}
        </span>
      ) : null}
      {(width || height) ? (
        <span className="inline-flex items-center gap-1">
          <span className="material-symbols-outlined text-[16px] text-primary">aspect_ratio</span>
          {t('ui.imageUpload.dimensionsHint', { width: width ?? '—', height: height ?? '—' })}
        </span>
      ) : null}
    </div>
  );
};

/**
 * انتخاب و بارگذاری تصویر (لوگو/بنر/کاور) — خروجی `{ id, url }`.
 *
 * ⚠️ آپلود بلافاصله پس از انتخاب فایل انجام می‌شود و شناسهٔ فایل برمی‌گردد؛
 * فرم‌ها به `FileId` نیاز دارند، نه دادهٔ base64. آپلود ناموفق مقدار قبلی را
 * پاک نمی‌کند تا کاربر مجبور به انتخاب دوباره نشود.
 */
export const ImageUploadField = ({
  label,
  hint,
  value,
  onChange,
  boxClassName = 'h-24 w-24',
  emptyIcon = 'add_photo_alternate',
  emptyLabel,
  maxKb,
  width,
  height,
  formats = 'JPG, PNG, WebP',
}) => {
  const inputId = useId();
  const { t } = useTranslation('common');
  const [uploading, setUploading] = useState(false);
  const limitHint = maxKb
    ? t('ui.imageUpload.limitHint', {
        size: maxKb,
        width: width ?? '—',
        height: height ?? '—',
      })
    : null;

  const handleFile = async (event) => {
    const file = event.target.files?.[0];

    // انتخاب دوبارهٔ همان فایل هم باید رویداد change بدهد.
    event.target.value = '';

    if (!file) return;

    if (maxKb && file.size > maxKb * 1024) {
      toast.error(t('ui.imageUpload.tooLarge', { size: maxKb }));
      return;
    }

    if ((width || height) && typeof createImageBitmap === 'function') {
      try {
        const bitmap = await createImageBitmap(file);
        if ((width && bitmap.width > width) || (height && bitmap.height > height)) {
          bitmap.close?.();
          toast.error(t('ui.imageUpload.dimensions', { width, height }));
          return;
        }
        bitmap.close?.();
      } catch {
        /* ابعاد قابل خواندن نبود؛ آپلود متوقف نمی‌شود. */
      }
    }

    setUploading(true);

    try {
      const uploaded = await filesApi.upload(file);
      onChange({ id: uploaded.id, url: uploaded.url });
    } catch (error) {
      toast.error(error?.message ?? t('ui.imageUpload.failed'));
    } finally {
      setUploading(false);
    }
  };

  return (
    <Field label={label} htmlFor={inputId} hint={hint ?? limitHint}>
      <div className="flex flex-wrap items-center gap-3">
        <label
          htmlFor={inputId}
          className={`relative flex items-center justify-center overflow-hidden rounded-xl border-2 border-dashed border-outline-variant/60 bg-surface-container-low transition hover:border-primary/40 ${boxClassName}`}
        >
          {value?.url ? (
            <img src={value.url} alt={label || t('ui.imageUpload.preview')} className="h-full w-full object-cover" />
          ) : (
            <span className="material-symbols-outlined text-[28px] text-primary">{emptyIcon}</span>
          )}

          <input
            id={inputId}
            type="file"
            accept="image/jpeg,image/png,image/webp"
            onChange={handleFile}
            disabled={uploading}
            className="absolute inset-0 cursor-pointer opacity-0"
          />
        </label>

        <div className="flex flex-col gap-1.5">
          <label
            htmlFor={inputId}
            className="inline-flex h-9 w-fit cursor-pointer items-center gap-1.5 rounded-xl bg-primary px-3 text-label-sm font-bold text-primary-fg transition-colors hover:bg-primary-container"
          >
            <span className="material-symbols-outlined text-[18px]">cloud_upload</span>
            {uploading ? t('ui.imageUpload.uploading') : (emptyLabel ?? t('ui.imageUpload.select'))}
          </label>

          {value?.url && (
            <button
              type="button"
              onClick={() => onChange(null)}
              className="inline-flex h-9 w-fit items-center gap-1.5 rounded-xl border border-outline-variant/40 bg-surface-container-lowest px-3 text-label-sm font-bold text-error transition-colors hover:bg-error/5"
            >
              <span className="material-symbols-outlined text-[18px]">delete</span>
              {t('ui.imageUpload.delete')}
            </button>
          )}
        </div>
      </div>
      <ImageUploadHint maxKb={maxKb} width={width} height={height} formats={formats} className="mt-2" />
    </Field>
  );
};
