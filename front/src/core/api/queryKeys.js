/**
 * کلیدهای پرس‌وجو — تک‌منبع حقیقت برای کش TanStack Query.
 *
 * قواعد (نقض نکنید):
 *  ۱) هیچ رشتهٔ کلید دستی در کامپوننت/hook نوشته نمی‌شود؛ همه از این‌جا.
 *  ۲) هر کلید لیست، پارامترها را در دل خود دارد تا فیلترهای مختلف کش جدا
 *     داشته باشند (`[...]`).
 *  ۳) کلید ریشه (`all`) برای ابطال دسته‌جمعی است: `queryClient.invalidateQueries
 *     ({ queryKey: QUERY_KEYS.care.all })`.
 */

/** ساخت کلید فهرست با پارامترهای عادی‌شده (حذف undefined/null). */
const listKey = (scope, params = {}) => {
  const normalized = Object.entries(params)
    .filter(([, value]) => value !== undefined && value !== null && value !== '')
    .sort(([a], [b]) => a.localeCompare(b));

  return normalized.length ? [scope, 'list', Object.fromEntries(normalized)] : [scope, 'list'];
};

export const QUERY_KEYS = Object.freeze({
  auth: Object.freeze({
    all: ['auth'],
    me: ['auth', 'me'],
    roles: ['auth', 'roles'],
  }),

  dictionary: Object.freeze({
    all: ['dictionary'],
    provinces: ['dictionary', 'provinces'],
    cities: (provinceId) => ['dictionary', 'cities', provinceId ?? 'all'],
    categories: (kind) => ['dictionary', 'categories', kind ?? 'all'],
  }),

  files: Object.freeze({
    all: ['files'],
    detail: (id) => ['files', 'detail', id],
  }),

  panel: Object.freeze({
    all: ['panel'],
    badges: ['panel', 'badges'],
  }),

  care: Object.freeze({
    all: ['care'],
    patients: (params) => listKey('care-patients', params),
    patientHistory: (id) => ['care', 'patient-history', id],
    doctors: (params) => listKey('care-doctors', params),
    services: (params) => listKey('care-services', params),
    specialties: () => ['care', 'specialties'],
    schedule: (doctorId) => ['care', 'schedule', doctorId],
    slots: (doctorId, date) => ['care', 'slots', doctorId, date ?? ''],
    appointments: (params) => listKey('care-appointments', params),
    encounters: (patientId) => ['care', 'encounters', patientId],
    prescriptions: (encounterId) => ['care', 'prescriptions', encounterId],
    queue: (doctorId) => ['care', 'queue', doctorId],
    myAppointments: ['me', 'appointments'],
    myDoctor: ['me', 'doctor'],
    exceptions: (doctorId) => ['care', 'exceptions', doctorId],
    waitlist: (params) => listKey('care-waitlist', params),
    inventory: (params) => listKey('care-inventory', params),
    invoices: (patientId) => ['care', 'invoices', patientId],
    expenses: () => ['care', 'expenses'],
    patientSummary: (patientId) => ['care', 'patient-summary', patientId],
    medications: (patientId) => ['care', 'medications', patientId],
    dental: (encounterId) => ['care', 'dental', encounterId],
    pregnancies: (patientId) => ['care', 'pregnancies', patientId],
    ultrasound: (patientId) => ['care', 'ultrasound', patientId],
  }),

  reports: Object.freeze({
    all: ['reports'],
    dashboard: (params) => listKey('reports-dashboard', params),
    revenue: (params) => listKey('reports-revenue', params),
    appointments: (params) => listKey('reports-appointments', params),
    doctors: (params) => listKey('reports-doctors', params),
  }),

  site: Object.freeze({
    home: ['site', 'home'],
    search: (term) => ['site', 'search', term ?? ''],
    stats: ['site', 'stats'],
    geoCountry: ['site', 'geo-country'],
    config: ['site', 'config'],
  }),

  public: Object.freeze({
    all: ['public'],
    doctors: (params) => listKey('public-doctors', params),
    services: (params) => listKey('public-services', params),
    specialties: () => ['public', 'specialties'],
    availability: (doctorId, date) => ['public', 'availability', doctorId, date ?? ''],
    board: (doctorId) => ['public', 'board', doctorId],
  }),
});
