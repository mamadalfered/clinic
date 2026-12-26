import { useTranslation } from 'react-i18next';
import { formatNumber } from '@/core/utils/persianNumber';

/**
 * کارت تکمیل پروفایل — جایگزین تب جداگانهٔ «وضعیت» در صفحهٔ ویرایش/تنظیمات.
 * چک‌لیست عمومی است؛ وضعیت‌های نقش‌محور در فرم همان نقش دیده می‌شوند.
 */
export const ProfileCompletionCard = ({ me }) => {
  const { t } = useTranslation('profile');
  const { t: tCommon } = useTranslation('common');

  const items = [
    { key: 'profile', labelKey: 'status.checklist.profile', done: Boolean(me?.fullName) && Boolean(me?.profileCompleted) },
    { key: 'mobile', labelKey: 'status.checklist.mobile', done: Boolean(me?.mobile) },
    { key: 'email', labelKey: 'status.checklist.email', done: Boolean(me?.email) },
  ];
  const completed = items.filter((item) => item.done).length;
  const percent = Math.round((completed / items.length) * 100);

  return (
    <div className="bg-surface-container-lowest rounded-2xl border border-outline-variant/30 shadow-sm p-4 flex flex-col gap-3">
      <div className="flex items-center justify-between">
        <span className="text-label-sm font-semibold text-on-surface">{t('completion.label')}</span>
        <span className="text-label-sm font-bold text-primary">
          {formatNumber(percent)}
          {tCommon('percent')}
        </span>
      </div>
      <div className="h-2 rounded-full bg-surface-container overflow-hidden">
        <div className="h-full bg-primary rounded-full" style={{ width: `${percent}%` }} />
      </div>
      <div className="flex flex-col gap-2">
        {items.map((item) => (
          <div key={item.key} className="flex items-center gap-2">
            <span
              className={`material-symbols-outlined text-[20px] ${
                item.done ? 'text-success' : 'text-outline'
              }`}
            >
              {item.done ? 'check_circle' : 'radio_button_unchecked'}
            </span>
            <span className="text-body-sm text-on-surface">
              {t(item.labelKey)}
            </span>
          </div>
        ))}
      </div>
    </div>
  );
};

export default ProfileCompletionCard;
