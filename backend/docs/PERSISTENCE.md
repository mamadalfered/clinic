# Persistence — مدل دادهٔ جاری

> این سند **موجودیت‌ها و مهاجرت واقعی همین اسکلت** را ثبت می‌کند. مدل دادهٔ
> هدفِ کلینیک (جداول مالی، پروندهٔ بالینی، صف، پیامک، …) در
> [`../../docs/clinic-app-plan.md`](../../docs/clinic-app-plan.md) §۷ تعریف شده
> و هنوز ساخته نشده است.

## ۱) قواعد داده (از چهارچوب)

- EF Core 8 / SQL Server؛ شناسه `Guid`.
- حذف نرم با فیلتر سراسری (`IsDeleted/DeletedAt`) روی موجودیت‌های حذف‌شدنی؛
  دیدن حذف‌شده‌ها فقط با `IgnoreQueryFilters` (حسابرسی).
- هم‌زمانی خوش‌بینانه با `rowversion` روی موجودیت‌های پرتنش.
- پول `decimal(18,2)`؛ زمان UTC؛ enum رشتهٔ کلید.
- `SaveChanges` فقط از `IUnitOfWork` در UseCase.

## ۲) موجودیت‌ها

### هویت (`Features/Auth`)
| موجودیت | نقش |
| --- | --- |
| `User` | حساب کاربر (موبایل/ایمیل/رمز/نام/وضعیت) |
| `UserRole` | نگاشت کاربر↔نقش با وضعیت بررسی |
| `RefreshToken` | فقط SHA-256 توکن؛ چرخش و ابطال |
| `OtpCode` | کد OTP هش‌شده + انقضا + شمارش تلاش + مصرف |
| `SensitiveChangeRequest` | صف تغییر فیلد حساس |

### فایل (`Features/Files`)
| موجودیت | نقش |
| --- | --- |
| `MediaFile` | متادیتای فایل (`MediaKind`, `MediaVisibility`, کلید ذخیره) |

### بالینی (`Features/Care`)
| موجودیت | نقش |
| --- | --- |
| `Patient` | بیمار (شمارهٔ پرونده، موبایل یکتا، مشخصات) |
| `Doctor` | پزشک/کارمند بالینی (تخصص، وضعیت) |
| `ClinicService` | خدمت (نام، تخصص، مدت، قیمت، ودیعه) |
| `DoctorSchedule` | برنامهٔ حضور پزشک (روز/ساعت/اسلات، ظرفیت، انتشار، پنجرهٔ اعتبار) |
| `ScheduleException` | استثنای یک‌روزه: مرخصی/تعطیلی (حذف اسلات) یا شیفت اضافه (افزودن) |
| `Invoice` / `InvoiceItem` | فاکتور بیمار (جمع/تخفیف/مانده/وضعیت) و ردیف‌ها |
| `Payment` | پرداخت (نقدی/کارت/آنلاین/اعتبار)، بیعانه، استرداد، فیلدهای درگاه |
| `Expense` | هزینهٔ کلینیک (دسته/مبلغ/تاریخ) |
| `ClinicAppointment` | نوبت (بیمار↔پزشک↔خدمت، وضعیت، مبدأ، مهلت hold) |
| `Encounter` | ویزیت/مراجعه (شکایت، علائم حیاتی، معاینه، تشخیص ICD، طرح، پیگیری) |
| `Prescription` | نسخهٔ یک ویزیت (یادداشت، تاریخ صدور) |
| `PrescriptionItem` | قلم دارو (نام، دوز، دفعات، تعداد روز، دستور) |
| `QueueTicket` | تیکت صف (شمارهٔ روزانه، وضعیت، مبدأ، حاضر، defer، زمان‌های پیش‌بینی/واقعی) |
| `QueueEvent` | تاریخچهٔ تغییر وضعیت تیکت |

### مشترک (`Common/Entities`)
| موجودیت | نقش |
| --- | --- |
| `AuditLog` | لاگ حسابرسی (کاربر، کنش، موجودیت، IP، زمان) |

## ۳) قیدهای کلیدی (برش `Care`)

- `UNIQUE (Mobile)` روی بیمار (رد موبایل تکراری).
- برنامهٔ حضور: رد بازهٔ **هم‌پوشان** برای یک پزشک.
- نوبت: رد **تداخل** اسلات؛ رزرو آنلاین با وضعیت `pendingPayment` + `ExpiresAt`.
- **ظرفیت اسلات:** هر `DoctorSchedule` مقدار `CapacityPerSlot` دارد. کنترل ظرفیت
  در سطح برنامه انجام می‌شود: شمارش نوبت‌های فعال روی همان زمان شروع، داخل
  تراکنش، و رد اگر به ظرفیت رسیده باشد. ایندکس `(DoctorId, StartAtUtc)` به‌همین
  دلیل **غیریکتا** است (چند نوبت روی یک شروع وقتی ظرفیت>۱ باشد مجاز است).

> تولید اسلات آزاد از برنامهٔ حضور (`GET /api/care/doctors/{id}/slots` و
> `/api/public/...`) در لحظه محاسبه می‌شود و ذخیره نمی‌گردد.

## ۴) مهاجرت‌ها

| مهاجرت | محتوا |
| --- | --- |
| `InitialClinic` | ساختار هویت + فایل + دامنهٔ `Care` (اولین برش) |
| `AddAppointmentSlotUniqueIndex` | ایندکس یکتای فیلترشدهٔ `(DoctorId, StartAtUtc)` روی نوبت‌های فعال (ضد دوبراگرفتن اسلات) |
| `AddClinicalRecords` | جداول `Encounters`، `Prescriptions`، `PrescriptionItems` |
| `AddQueue` | جداول `QueueTickets`، `QueueEvents` + ایندکس یکتای `(DoctorId, ServiceDate, QueueNumber)` |
| `AddScheduleCapacityAndExceptions` | ستون‌های `CapacityPerSlot/IsPublished/ValidFrom/ValidTo` روی `DoctorSchedules`، جدول `ScheduleExceptions`، و تبدیل ایندکس `(DoctorId, StartAtUtc)` نوبت از یکتا به غیریکتا (ظرفیت>۱) |
| `AddBilling` | جداول `Invoices/InvoiceItems/Payments/Expenses` + ستون `CreditBalance` روی `Patients` |
| `AddNotifications` | جدول `SmsLogs` (سابقهٔ پیامک/یادآوری) |
| `AddStructuredPatientRecord` | ستون `BloodType` روی `Patients` + جداول `PatientAllergies`، `PatientConditions`، `PatientFamilyHistories`، `PatientAttachments` |
| `AddSpecialtyModules` | جداول `DentalChartEntries`، `PregnancyRecords`، `PrenatalVisits`، `UltrasoundReports` |
| `AddSpecialtyCatalog` | جدول `Specialties` (کلید/عنوان/آیکون/ترتیب/فعال، ایندکس یکتای `Key`) |
| `AddWaitlist` | جدول `WaitlistEntries` (بیمار/پزشک/تاریخ دلخواه/وضعیت، ایندکس‌های `DoctorId+Status` و `PatientId+Date`) |
| `AddInventory` | جدول `InventoryItems` (نام/دسته/واحد/مقدار/حد سفارش/فعال) با ایندکس `IsActive+Category` |
| `AddRefillAndInteractions` | ستون‌های `RefillsAllowed`/`RefillsUsed` روی `PrescriptionItems` + جدول `DrugInteractionRules` |
| `AddPatientEmergencyContact` | ستون `EmergencyContact` روی `Patients` |
| `AddConsultTimer` | ستون `StartedAtUtc` روی `QueueTickets` (تایمر ویزیت) |

اجرای مهاجرت روی سرور: [`DB-MIGRATIONS.md`](./DB-MIGRATIONS.md).

## ۵) افزودن موجودیت/مهاجرت (قاعده)

1. موجودیت در `1.Core/Features/<F>/Entities` (بدون EF).
2. پیکربندی + مخزن در `3.Infrastructure`؛ `IUnitOfWork` مرز تراکنش.
3. مهاجرت با `dotnet ef` (گارد `EF.IsDesignTime`).
4. به‌روزرسانی همین سند + `API-CONTRACT.md` و، در صورت انتخاب برگشت‌ناپذیر، ADR.
