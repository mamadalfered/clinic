/**
 * کاتالوگ تخصص‌ها (UI) — کلیدها با `CareSpecialties` بک‌اند هم‌نام‌اند و برچسب
 * از `care:doctors.specialties.*` می‌آید.
 *
 * ⚠️ تا وقتی مدیریت تخصص (موجودیت در دیتابیس) ساخته نشود، این فهرست
 * مرجع نمایش است. پس از آن، از `GET /api/public/specialties` خوانده می‌شود.
 */
export const SPECIALTY_OPTIONS = [
  { key: 'general', icon: 'stethoscope' },
  { key: 'dentistry', icon: 'dentistry' },
  { key: 'gynecology', icon: 'pregnant_woman' },
  { key: 'ultrasound', icon: 'monitor_heart' },
];
