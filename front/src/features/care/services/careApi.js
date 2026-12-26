import { api } from '@/core/api/http';

/**
 * API پذیرش کلینیک — بیمار، پزشک، خدمت، برنامهٔ حضور و نوبت.
 *
 * ⚠️ همهٔ مسیرها مجوز دارند: خواندن `care.read` و نوشتن `care.write`.
 */
export const careApi = {
  patients: (params = {}) => api.get('/care/patients', { params }),
  createPatient: (payload) => api.post('/care/patients', payload),
  patientHistory: (id) => api.get(`/care/patients/${id}/history`),

  doctors: (params = {}) => api.get('/care/doctors', { params }),
  createDoctor: (payload) => api.post('/care/doctors', payload),
  updateDoctor: (id, payload, isActive) =>
    api.put(`/care/doctors/${id}`, payload, { params: { isActive } }),

  schedule: (doctorId) => api.get(`/care/doctors/${doctorId}/schedule`),
  setSchedule: (doctorId, slots) => api.put(`/care/doctors/${doctorId}/schedule`, { slots }),
  slots: (doctorId, date) => api.get(`/care/doctors/${doctorId}/slots`, { params: { date } }),

  services: (params = {}) => api.get('/care/services', { params }),
  createService: (payload) => api.post('/care/services', payload),

  /* ---------- کاتالوگ تخصص‌ها ---------- */
  specialties: () => api.get('/care/specialties'),
  createSpecialty: (payload) => api.post('/care/specialties', payload),
  updateSpecialty: (id, payload) => api.put(`/care/specialties/${id}`, payload),
  deleteSpecialty: (id) => api.delete(`/care/specialties/${id}`),
  publicSpecialties: () => api.get('/public/specialties'),

  appointments: (params = {}) => api.get('/care/appointments', { params }),
  book: (payload) => api.post('/care/appointments', payload),
  cancel: (id, reason) => api.post(`/care/appointments/${id}/cancel`, { reason }),
  reschedule: (id, startAtUtc) => api.put(`/care/appointments/${id}/reschedule`, { startAtUtc }),

  /* ---------- عمومی (رزرو آنلاین بیمار، بدون ورود) ---------- */
  publicDoctors: (params = {}) => api.get('/public/doctors', { params }),
  publicServices: (params = {}) => api.get('/public/services', { params }),
  publicAvailability: (doctorId, date) =>
    api.get(`/public/doctors/${doctorId}/availability`, { params: { date } }),
  publicBook: (payload) => api.post('/public/appointments', payload),

  /* ---------- بالینی: ویزیت و نسخه ---------- */
  encounters: (patientId) => api.get(`/care/patients/${patientId}/encounters`),
  createEncounter: (patientId, payload) => api.post(`/care/patients/${patientId}/encounters`, payload),
  prescriptions: (encounterId) => api.get(`/care/encounters/${encounterId}/prescriptions`),
  createPrescription: (encounterId, payload) => api.post(`/care/encounters/${encounterId}/prescriptions`, payload),

  /* ---------- صف پذیرش ---------- */
  queueState: (doctorId) => api.get(`/queue/${doctorId}`),
  enqueue: (doctorId, payload) => api.post(`/queue/${doctorId}/enqueue`, payload),
  checkIn: (ticketId) => api.post(`/queue/tickets/${ticketId}/checkin`),
  callNext: (doctorId) => api.post(`/queue/${doctorId}/call-next`),
  startConsult: (ticketId) => api.post(`/queue/tickets/${ticketId}/start`),
  finishConsult: (ticketId, actualMinutes) =>
    api.post(`/queue/tickets/${ticketId}/finish`, { actualMinutes }),
  markAbsent: (ticketId) => api.post(`/queue/tickets/${ticketId}/absent`),
  publicBoard: (doctorId) => api.get(`/public/queue/${doctorId}`),
  myDoctor: () => api.get('/me/doctor'),
  linkMyDoctor: () => api.post('/me/doctor/link', {}),

  /* ---------- پنل بیمار ---------- */
  myAppointments: () => api.get('/me/appointments'),

  /* ---------- استثناهای برنامهٔ حضور ---------- */
  exceptions: (doctorId, params = {}) => api.get(`/care/doctors/${doctorId}/exceptions`, { params }),
  addException: (doctorId, payload) => api.post(`/care/doctors/${doctorId}/exceptions`, payload),
  removeException: (id) => api.delete(`/care/exceptions/${id}`),

  /* ---------- مالی ---------- */
  invoices: (patientId) => api.get(`/billing/patients/${patientId}/invoices`),
  createInvoice: (patientId, payload) => api.post(`/billing/patients/${patientId}/invoices`, payload),
  recordPayment: (patientId, payload) => api.post(`/billing/patients/${patientId}/payments`, payload),
  expenses: (params = {}) => api.get('/billing/expenses', { params }),
  addExpense: (payload) => api.post('/billing/expenses', payload),

  /* ---------- پروندهٔ ساخت‌یافته ---------- */
  patientSummary: (patientId) => api.get(`/care/patients/${patientId}/summary`),
  setBloodType: (patientId, bloodType) => api.put(`/care/patients/${patientId}/blood-type`, { bloodType }),
  addAllergy: (patientId, payload) => api.post(`/care/patients/${patientId}/allergies`, payload),
  removeAllergy: (id) => api.delete(`/care/patients/allergies/${id}`),
  addCondition: (patientId, payload) => api.post(`/care/patients/${patientId}/conditions`, payload),
  removeCondition: (id) => api.delete(`/care/patients/conditions/${id}`),
  addFamilyHistory: (patientId, payload) => api.post(`/care/patients/${patientId}/family-history`, payload),
  removeFamilyHistory: (id) => api.delete(`/care/patients/family-history/${id}`),
  addAttachment: (patientId, payload) => api.post(`/care/patients/${patientId}/attachments`, payload),
  removeAttachment: (id) => api.delete(`/care/patients/attachments/${id}`),

  /* ---------- گزارش/داشبورد ---------- */
  dashboard: (params = {}) => api.get('/reports/dashboard', { params }),
  revenueTrend: (params = {}) => api.get('/reports/revenue', { params }),
  appointmentsTrend: (params = {}) => api.get('/reports/appointments', { params }),
  // Waitlist
  waitlist: (params = {}) => api.get('/care/waitlist', { params }),
  addWaitlist: (payload) => api.post('/care/waitlist', payload),
  setWaitlistStatus: (id, status) => api.put(`/care/waitlist/${id}/status`, { status }),
  removeWaitlist: (id) => api.delete(`/care/waitlist/${id}`),
  // Inventory
  inventory: (params = {}) => api.get('/care/inventory', { params }),
  createInventory: (payload) => api.post('/care/inventory', payload),
  updateInventory: (id, payload) => api.put(`/care/inventory/${id}`, payload),
  adjustStock: (id, direction, amount) => api.put(`/care/inventory/${id}/stock`, { direction, amount }),
  // Refill + drug interactions
  issueRefill: (prescriptionId, itemId) => api.put(`/care/prescriptions/${prescriptionId}/items/${itemId}/refill`),
  checkInteractions: (drugNames) => api.post('/care/drug-interactions/check', { drugNames }),
  // Emergency contact + medication history
  setEmergencyContact: (id, emergencyContact) => api.put(`/care/patients/${id}/emergency-contact`, { emergencyContact }),
  patientMedications: (id) => api.get(`/care/patients/${id}/medications`),
  doctorPerformance: (params = {}) => api.get('/reports/doctors', { params }),

  /* ---------- ماژول‌های تخصصی ---------- */
  dental: (encounterId) => api.get(`/care/encounters/${encounterId}/dental`),
  addDental: (encounterId, payload) => api.post(`/care/encounters/${encounterId}/dental`, payload),
  removeDental: (id) => api.delete(`/care/dental/${id}`),
  pregnancies: (patientId) => api.get(`/care/patients/${patientId}/pregnancies`),
  createPregnancy: (patientId, payload) => api.post(`/care/patients/${patientId}/pregnancies`, payload),
  addPrenatal: (pregnancyId, payload) => api.post(`/care/pregnancies/${pregnancyId}/visits`, payload),
  setPregnancyStatus: (pregnancyId, status) => api.put(`/care/pregnancies/${pregnancyId}/status`, { status }),
  ultrasound: (patientId) => api.get(`/care/patients/${patientId}/ultrasound`),
  addUltrasound: (patientId, payload) => api.post(`/care/patients/${patientId}/ultrasound`, payload),
  removeUltrasound: (id) => api.delete(`/care/ultrasound/${id}`),
};
