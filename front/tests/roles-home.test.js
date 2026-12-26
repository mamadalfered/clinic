import { describe, it, expect } from 'vitest';
import { homeForRoles, STAFF_HOME, PATIENT_HOME, DOCTOR_HOME } from '@/core/access/roles';
import { PERMISSIONS } from '@/core/access/permissions';

/* مقصد بعد از ورود باید نقش‌آگاه باشد؛ وگرنه بیمار (بدون care.read) وارد پنل
   پرسنل می‌شود و گارد او را به /forbidden می‌اندازد — همان باگی که رخ داد. */
describe('homeForRoles', () => {
  it('sends staff (has care.read) to the clinic panel', () => {
    const hasPermission = (p) => p === PERMISSIONS.CARE_READ;
    expect(homeForRoles(hasPermission)).toBe(STAFF_HOME);
  });

  it('sends a patient (no care.read) to their appointments, not the panel', () => {
    const hasPermission = () => false;
    expect(homeForRoles(hasPermission)).toBe(PATIENT_HOME);
    expect(homeForRoles(hasPermission)).not.toBe(STAFF_HOME);
  });

  it('defaults to the patient home when permission checker is missing', () => {
    expect(homeForRoles()).toBe(PATIENT_HOME);
  });

  it('sends a doctor (role) to the doctor panel, ahead of the staff panel', () => {
    const hasPermission = (p) => p === PERMISSIONS.CARE_READ;
    const hasRole = (r) => r === 'doctor';
    expect(homeForRoles(hasPermission, hasRole)).toBe(DOCTOR_HOME);
  });

  it('keeps non-doctor staff on the clinic panel', () => {
    const hasPermission = (p) => p === PERMISSIONS.CARE_READ;
    const hasRole = (r) => r === 'receptionist';
    expect(homeForRoles(hasPermission, hasRole)).toBe(STAFF_HOME);
  });
});
