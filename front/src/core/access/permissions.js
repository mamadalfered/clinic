/**
 * کاتالوگ مجوزهای فرانت — آینهٔ دقیق کلیدهای بک‌اند.
 *
 * ⚠️ یک کلید تایپوشده این‌جا یعنی دکمه/منو بی‌صدا مخفی می‌ماند. برای همین،
 * اسکریپت `npm run check:permissions` این فایل را با
 * `backend/1.Core/Clinic.Core/Common/Security/PermissionKeys.cs` مقایسه می‌کند.
 *
 * ⚠️ این کاتالوگ فقط برای «نمایش» است؛ امنیت واقعی در سرور و با
 * [Authorize(Policy=...)] اعمال می‌شود.
 */
export const PERMISSIONS = Object.freeze({
  /* ---------- کلینیک (بیمار، پزشک، خدمت، حضور، نوبت) ---------- */
  CARE_READ: 'care.read',
  CARE_WRITE: 'care.write',
  CARE_PII: 'care.pii',

  /* ---------- گزارش و داشبورد ---------- */
  REPORTS_READ: 'reports.read',

  /* ---------- مالی/صندوق ---------- */
  BILLING_READ: 'billing.read',
  BILLING_WRITE: 'billing.write',

  /* ---------- موجودی انبار ---------- */
  INVENTORY_READ: 'inventory.read',
  INVENTORY_WRITE: 'inventory.write',

  /* ---------- مدیریت کاتالوگ تخصص ---------- */
  SPECIALTIES_MANAGE: 'specialties.manage',

  /* ---------- فایل ---------- */
  FILES_UPLOAD: 'files.upload',
  FILES_MANAGE: 'files.manage',
});
