import { useTranslation } from 'react-i18next';
import { Button } from '@/shared/ui/Button';
import { Modal } from '@/shared/ui/Modal';

/**
 * تأییدیهٔ عملیات خطرناک (حذف، لغو، ...).
 *
 * ⚠️ دکمهٔ تأیید عمداً پیش‌فرض فوکوس نیست (autofocus نشده) تا کاربر با
 * زدن Enter تصادفی، رکورد را حذف نکند.
 */
export const ConfirmDialog = ({
  open,
  title,
  description,
  confirmLabel,
  cancelLabel,
  tone = 'danger',
  loading = false,
  onConfirm,
  onClose,
}) => {
  const { t } = useTranslation('common');

  return (
    <Modal
      open={open}
      onClose={loading ? undefined : onClose}
      title={title ?? t('ui.confirmDialog.title')}
      description={description}
      size="sm"
      footer={
        <>
          <Button variant="ghost" onClick={onClose} disabled={loading}>
            {cancelLabel ?? t('actions.cancel')}
          </Button>
          <Button variant={tone === 'danger' ? 'danger' : 'primary'} onClick={onConfirm} loading={loading}>
            {confirmLabel ?? t('ui.confirmDialog.confirm')}
          </Button>
        </>
      }
    >
      <p className="text-sm leading-6 text-fg-muted">{t('ui.confirmDialog.body')}</p>
    </Modal>
  );
};
