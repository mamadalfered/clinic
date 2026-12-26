namespace Clinic.Core.Common.Localization;

/// <summary>
/// پیام‌های کاربری لایهٔ Core — Core به ASP.NET Localization وابسته نیست؛
/// در شروع برنامه یک تابع ترجمه با <see cref="UseLocalizer"/> تزریق می‌شود.
///
/// <para>
/// ⚠️ در نبود تزریق (تست واحد) متن فارسی قبلی برگردانده می‌شود. کلیدهای جدید
/// باید هم‌زمان در <c>SharedResource.resx</c> و <c>SharedResource.en.resx</c>
/// اضافه شوند؛ وگرنه در API خود کلید نمایش داده می‌شود.
/// </para>
/// </summary>
public static class UserMessages
{
    private static readonly Dictionary<string, string> PersianFallbacks = new()
    {
        /* ---- Auth ---- */
        ["auth.profileAlreadyCompleted"] = "پروفایل شما قبلاً تکمیل شده است.",
        ["auth.roleNotAllowed"] = "نقش انتخاب‌شده مجاز نیست.",
        ["auth.roleAlreadyActive"] = "این نقش قبلاً برای شما فعال است.",
        ["auth.rolePendingApproval"] = "درخواست این نقش در انتظار تأیید ادمین است.",
        ["auth.roleInactive"] = "این نقش غیرفعال شده و فقط ادمین می‌تواند آن را فعال کند.",
        ["auth.mobileInvalid"] = "شمارهٔ موبایل معتبر نیست. نمونهٔ درست: ۰۹۱۲۳۴۵۶۷۸۹",
        ["auth.validation.fullNameMinLength"] = "نام و نام خانوادگی باید حداقل ۳ کاراکتر باشد.",
        ["auth.validation.fullNameMaxLength"] = "نام و نام خانوادگی حداکثر ۲۰۰ کاراکتر است.",
        ["auth.sensitiveOwnerInvalid"] = "مالک درخواست نامعتبر است.",
        ["auth.sensitiveFieldNotAllowed"] = "فیلد درخواستی برای تغییر حساس مجاز نیست.",
        ["auth.validation.newValueRequired"] = "مقدار جدید الزامی است.",
        ["auth.validation.newValueMaxLength"] = "مقدار جدید حداکثر ۵۰۰ کاراکتر است.",
        ["auth.sensitiveAlreadyReviewed"] = "این درخواست قبلاً بررسی شده است.",

        /* ---- قالب‌های مشترک اعتبارسنجی ---- */
        ["validation.textMinLength"] = "{0} باید حداقل {1} کاراکتر باشد.",
        ["validation.textMaxLength"] = "{0} حداکثر {1} کاراکتر است.",
        ["validation.valueMaxLength"] = "مقدار واردشده حداکثر {0} کاراکتر است.",
        ["site.search.typeInvalid"] = "نوع جست‌وجو نامعتبر است.",
        ["moderation.reasonRequired"] = "برای رد/تعلیق/آرشیو، وارد کردن دلیل (حداقل ۵ کاراکتر) الزامی است.",
        ["support.validation.cannedTitle"] = "عنوان پاسخ آماده باید بین ۲ تا ۱۵۰ کاراکتر باشد.",
        ["support.validation.cannedBody"] = "متن پاسخ آماده باید بین ۵ تا ۴۰۰۰ کاراکتر باشد.",
        ["support.validation.assigneeInvalid"] = "مسئول انتخاب‌شده باید یکی از اعضای فعال پشتیبانی باشد.",
        ["support.ticket.assigned"] = "مسئول تیکت تغییر کرد.",
        ["support.ticket.noteAdded"] = "یادداشت داخلی ثبت شد.",
        ["support.canned.notFound"] = "پاسخ آماده پیدا نشد.",
        ["support.canned.created"] = "پاسخ آماده ایجاد شد.",
        ["support.canned.updated"] = "پاسخ آماده به‌روزرسانی شد.",
        ["support.canned.deleted"] = "پاسخ آماده حذف شد.",
        ["support.report.idsInvalid"] = "هدف گزارش نامعتبر است.",
        ["support.report.targetInvalid"] = "نوع هدف گزارش نامعتبر است.",
        ["support.report.reasonInvalid"] = "دلیل گزارش نامعتبر است.",
        ["support.report.descriptionLength"] = "توضیح گزارش باید بین ۵ تا ۲۰۰۰ کاراکتر باشد.",
        ["support.report.statusInvalid"] = "وضعیت گزارش نامعتبر است.",
        ["support.report.notFound"] = "گزارش پیدا نشد.",
        ["support.report.duplicate"] = "برای این هدف یک گزارش باز دارید.",
        ["support.report.self"] = "نمی‌توانید خودتان را گزارش کنید.",
        ["support.report.created"] = "گزارش تخلف ثبت شد.",
        ["support.report.statusChanged"] = "وضعیت گزارش تغییر کرد.",
        ["verification.idsInvalid"] = "هدف تأیید هویت نامعتبر است.",
        ["verification.targetInvalid"] = "نوع هدف تأیید هویت نامعتبر است.",
        ["verification.statusInvalid"] = "وضعیت تأیید هویت نامعتبر است.",
        ["verification.notOwned"] = "این پروفایل متعلق به شما نیست.",
        ["verification.duplicate"] = "برای این پروفایل یک درخواست باز دارید.",
        ["verification.notFound"] = "درخواست تأیید هویت پیدا نشد.",
        ["verification.reviewInvalid"] = "تصمیم/دلیل بررسی نامعتبر است.",
        ["verification.created"] = "درخواست تأیید هویت ثبت شد.",
        ["verification.reviewed"] = "وضعیت تأیید هویت ثبت شد.",

        /* ---- Company ---- */
        ["company.field.name"] = "نام شرکت",
        ["company.field.projectTitle"] = "عنوان پروژه",
        ["company.validation.industryInvalid"] = "گروه صنعت شرکت نامعتبر است.",
        ["company.validation.ownerInvalid"] = "مالک شرکت نامعتبر است.",
        ["company.validation.statusInvalid"] = "وضعیت شرکت نامعتبر است.",
        ["company.validation.slugLength"] = "نشانی شرکت باید بین ۳ تا ۸۰ کاراکتر باشد.",
        ["company.validation.slugChars"] = "نشانی شرکت فقط می‌تواند شامل حروف لاتین، رقم و خط تیره باشد.",
        ["company.validation.staffInvalid"] = "شرکت یا کاربر نامعتبر است.",
        ["company.validation.projectCompanyInvalid"] = "شرکت نامعتبر است.",
        ["company.notFound"] = "شرکت موردنظر پیدا نشد.",
        ["company.featuredNeedsVerify"] = "فقط شرکت تأییدشده را می‌توان به ویژه‌ها افزود.",
        ["company.alreadyExists"] = "شما قبلاً یک شرکت ثبت کرده‌اید.",
        ["company.slugTaken"] = "این نشانی شرکت قبلاً استفاده شده است.",
        ["company.userNotFound"] = "کاربری با این مشخصات پیدا نشد.",
        ["company.ownerCannotBeStaff"] = "مالک شرکت به‌عنوان کارمند قابل افزودن نیست.",
        ["company.userAlreadyStaff"] = "این کاربر قبلاً کارمند شرکت است.",
        ["company.staffLimit"] = "حداکثر {0} کارمند برای هر شرکت مجاز است.",
        ["company.mobileOrEmailRequired"] = "شمارهٔ موبایل یا ایمیل کاربر الزامی است.",
        ["company.userNotStaff"] = "این کاربر کارمند شرکت نیست.",
        ["company.projectNotFound"] = "پروژهٔ موردنظر پیدا نشد.",

        /* ---- Farm ---- */
        ["farm.field.name"] = "نام دامداری",
        ["farm.notFound"] = "دامداری موردنظر پیدا نشد.",
        ["farm.featuredNeedsActive"] = "فقط دامداری فعال را می‌توان به ویژه‌ها افزود.",
        ["farm.forbidden"] = "به این دامداری دسترسی ندارید.",
        ["farm.editForbidden"] = "اجازهٔ تغییر این دامداری را ندارید.",
        ["farm.userNotFound"] = "کاربری با این مشخصات پیدا نشد.",
        ["farm.memberAlready"] = "این کاربر قبلاً عضو دامداری است.",
        ["farm.mobileOrEmailRequired"] = "شمارهٔ موبایل یا ایمیل کاربر الزامی است.",
        ["farm.ownerCannotRemove"] = "مالک دامداری قابل حذف نیست.",
        ["farm.userNotMember"] = "این کاربر عضو دامداری نیست.",
        ["farm.validation.ownerInvalid"] = "مالک دامداری نامعتبر است.",
        ["farm.validation.herdRange"] = "تعداد دام باید بین ۰ تا ۱٬۰۰۰٬۰۰۰ باشد.",
        ["farm.validation.establishedYear"] = "سال تأسیس معتبر نیست.",
        ["farm.validation.nameLength"] = "نام دامداری باید بین ۳ تا ۱۶۰ کاراکتر باشد.",
        ["farm.validation.memberInvalid"] = "دامداری یا کاربر نامعتبر است.",
        ["farm.validation.roleInvalid"] = "نقش عضو دامداری نامعتبر است.",
        ["farm.validation.herdCountInvalid"] = "تعداد دام نامعتبر است.",
        ["farm.validation.mortalityTooHigh"] = "تعداد تلفات نمی‌تواند از تعداد دام بیشتر باشد.",
        ["farm.validation.milkNegative"] = "مقدار شیر نمی‌تواند منفی باشد.",
        ["farm.validation.reportTitleLength"] = "عنوان گزارش باید بین ۳ تا ۲۰۰ کاراکتر باشد.",
        ["farm.validation.historyScope"] = "دامنهٔ مشاهدهٔ تاریخچه باید managers یا members باشد.",

        /* ---- Checklist ---- */
        ["checklist.entitlementRequired"] =
            "این چک‌لیست مخصوص دامداری‌هایی است که محصول را خریداری کرده‌اند.",
        ["checklist.farmRequired"] = "برای اجرای چک‌لیست محصول، دامداری را انتخاب کنید.",
        ["checklist.historyForbidden"] = "اجازهٔ مشاهدهٔ تاریخچهٔ این چک‌لیست را ندارید.",
        ["checklist.visibilityForbidden"] =
            "تنها مالک یا مدیر دامداری می‌تواند دامنهٔ مشاهدهٔ تاریخچه را تعیین کند.",
        ["checklist.action.idsInvalid"] = "شناسهٔ چک‌لیست یا سوال برای اکشن نامعتبر است.",
        ["checklist.action.triggerInvalid"] = "مقدار محرک اکشن نامعتبر است.",
        ["checklist.action.clinicMax"] = "متن پیام اکشن حداکثر {0} کاراکتر است.",
        ["checklist.action.recipientRequired"] = "حداقل یک گیرنده برای اکشن انتخاب کنید.",
        ["checklist.action.mobilesMax"] = "حداکثر {0} شمارهٔ آزاد برای هر اکشن مجاز است.",
        ["checklist.action.mobileInvalid"] = "شمارهٔ موبایل گیرنده معتبر نیست.",
        ["checklist.action.channelInvalid"] = "کانال ارسال اکشن نامعتبر است.",
        ["checklist.action.statusInvalid"] = "وضعیت ارسال اکشن نامعتبر است.",
        ["checklist.rule.notFound"] = "قاعدهٔ اکشن پیدا نشد.",
        ["checklist.rule.triggerMismatch"] = "مقدار محرک با نوع یا گزینه‌های این سوال هم‌خوان نیست.",
        ["checklist.rule.saved"] = "قواعد اکشن ذخیره شد.",

        /* ---- Site settings ---- */
        ["site.validation.languageRequired"] = "حداقل یک زبان باید فعال باشد.",        ["site.validation.languageInvalid"] = "کد زبان معتبر نیست.",
        ["site.validation.countryInvalid"] = "کد کشور معتبر نیست.",
        ["site.validation.defaultLanguageInvalid"] = "زبان پیش‌فرض باید یکی از زبان‌های فعال باشد.",
        ["site.settings.saved"] = "تنظیمات سایت ذخیره شد.",

        /* ---- Job moderation ---- */
        ["job.rejectionReasonRequired"] = "برای رد آگهی، نوشتن دلیل رد الزامی است.",
        ["job.approved"] = "آگهی تأیید و منتشر شد.",
        ["job.rejected"] = "آگهی رد شد.",
        ["job.application.withdrawNotAllowed"] = "این درخواست قابل انصراف نیست.",
        ["job.application.answerRequired"] = "پاسخ به سوالات اجباری آگهی الزامی است.",
        ["job.application.resumeRequired"] = "برای این آگهی ارسال رزومه (PDF یا Word) الزامی است.",
        ["job.validation.applicationModeInvalid"] = "نوع تقاضای استخدام نامعتبر است.",
        ["job.applicationWithdrawn"] = "از درخواست انصراف داده شد.",
        ["dictionary.category.orderInvalid"] = "ترتیب نمایش نامعتبر است.",
        ["dictionary.category.priceInvalid"] = "قیمت جایگاه نامعتبر است.",
        ["dictionary.category.durationInvalid"] = "مدت نمایش باید حداقل یک روز باشد.",
        ["dictionary.category.duplicate"] = "این کلید قبلاً تعریف شده است.",
        ["dictionary.category.notFound"] = "آیتم کاتالوگ پیدا نشد.",
        ["dictionary.category.created"] = "آیتم کاتالوگ ایجاد شد.",
        ["dictionary.category.updated"] = "آیتم کاتالوگ به‌روزرسانی شد.",
        ["staffRole.nameInvalid"] = "نام نقش باید بین ۲ تا ۱۲۰ کاراکتر باشد.",
        ["staffRole.baseRoleInvalid"] = "نقش پایه نامعتبر است.",
        ["staffRole.notFound"] = "نقش پیدا نشد.",
        ["staffRole.inactive"] = "این نقش غیرفعال است.",
        ["staffRole.mobileRequired"] = "شمارهٔ موبایل کاربر را وارد کنید.",
        ["staffRole.userNotFound"] = "کاربری با این موبایل پیدا نشد.",
        ["staffRole.alreadyAssigned"] = "این کاربر قبلاً به نقش اختصاص یافته است.",
        ["staffRole.assignmentNotFound"] = "اختصاص نقش پیدا نشد.",
        ["ad.campaign.invalid"] = "درخواست تبلیغ نامعتبر است.",
        ["ad.campaign.titleLength"] = "عنوان درخواست تبلیغ باید بین ۳ تا ۲۰۰ کاراکتر باشد.",
        ["ad.campaign.notFound"] = "درخواست تبلیغ پیدا نشد.",
        ["ad.campaign.statusInvalid"] = "وضعیت درخواست تبلیغ نامعتبر است.",
        ["ad.inquiry.notFound"] = "آگهی استعلام پیدا نشد.",
        ["ad.inquiry.invalid"] = "اطلاعات آگهی استعلام نامعتبر است.",
        ["ad.inquiry.ownOffer"] = "نمی‌توانید برای آگهی خودتان پیشنهاد ثبت کنید.",
        ["ad.inquiry.notOwned"] = "این آگهی استعلام متعلق به شما نیست.",
        ["ad.inquiry.answerRequired"] = "پاسخ به سوالات اجباری الزامی است.",
        ["ad.offer.invalid"] = "اطلاعات پیشنهاد نامعتبر است.",
        ["ad.offer.notFound"] = "پیشنهاد پیدا نشد.",
        ["company.delegation.staffInvalid"] = "کارمند انتخاب‌شده عضو این شرکت نیست.",
        ["company.delegation.expiryPast"] = "تاریخ پایان تفویض باید در آینده باشد.",
        ["company.delegation.notFound"] = "تفویض دسترسی پیدا نشد.",
        ["contribution.invalid"] = "اطلاعات مشارکت نامعتبر است.",
        ["contribution.notFound"] = "مشارکت پیدا نشد.",
        ["site.validation.mediaLimitInvalid"] = "محدودیت حجم رسانه نامعتبر است.",
        ["site.validation.mediaSizeInvalid"] = "ابعاد رسانه نامعتبر است.",
        ["product.video.invalid"] = "ویدئوی محصول نامعتبر است.",
        ["product.video.notFound"] = "ویدئو پیدا نشد.",
        ["product.doc.limit"] = "حداکثر تعداد مستند مجاز پلن شما {{0}} مورد است.",
        ["product.video.limitCount"] = "حداکثر تعداد ویدئوی مجاز پلن شما {{0}} مورد است.",
        ["product.video.limitSize"] = "حجم کل ویدئوها از سقف پلن ({{0}} مگابایت) بیشتر می‌شود.",
        ["product.review.requiresDocsAccess"] = "برای ثبت نظر، ابتدا باید دسترسی مشاهدهٔ مستندات این محصول تأیید شود.",
        ["product.question.invalid"] = "پرسش نامعتبر است.",
        ["product.question.length"] = "متن پرسش باید بین ۳ تا ۱۵۰۰ کاراکتر باشد.",
        ["product.question.notFound"] = "پرسش پیدا نشد.",
        ["product.answer.length"] = "متن پاسخ باید بین ۲ تا ۲۰۰۰ کاراکتر باشد.",
        ["billing.plan.limit.productVideos"] = "تعداد ویدئو",
        ["billing.plan.limit.videoMb"] = "حجم ویدئو",

        /* ---- Vet clinical cases ---- */
        ["vet.case.idsInvalid"] = "دام، دامداری یا دامپزشک پرونده نامعتبر است.",
        ["vet.case.complaintLength"] = "شکایت اصلی باید بین ۳ تا ۵۰۰ کاراکتر باشد.",
        ["vet.case.followUpBeforeVisit"] = "تاریخ پیگیری نمی‌تواند پیش از تاریخ بازدید باشد.",
        ["vet.case.closedLocked"] = "پروندهٔ بسته‌شده قابل ویرایش نیست؛ ابتدا بازش کنید.",
        ["vet.case.notFound"] = "پروندهٔ بالینی پیدا نشد.",
        ["vet.case.forbidden"] = "به این پروندهٔ بالینی دسترسی ندارید.",
        ["vet.case.statusInvalid"] = "وضعیت پرونده نامعتبر است.",
        ["vet.case.animalNotFound"] = "دام موردنظر پیدا نشد.",
        ["vet.case.created"] = "پروندهٔ بالینی ثبت شد.",
        ["vet.case.updated"] = "پروندهٔ بالینی به‌روزرسانی شد.",
        ["vet.case.statusChanged"] = "وضعیت پرونده تغییر کرد.",

        /* ---- Consulting session notes ---- */
        ["consulting.note.idsInvalid"] = "نوبت یا مشاور یادداشت نامعتبر است.",
        ["consulting.note.contentLength"] = "متن یادداشت باید بین ۲ تا ۴۰۰۰ کاراکتر باشد.",
        ["consulting.note.appointmentNotFound"] = "نوبت موردنظر پیدا نشد.",
        ["consulting.note.notProvider"] = "این نوبت متعلق به شما نیست.",
        ["consulting.note.saved"] = "یادداشت جلسه ذخیره شد.",
        ["consulting.note.deleted"] = "یادداشت جلسه حذف شد.",
    };

    private static Func<string, string>? _localize;

    /// <summary>اتصال ترجمهٔ منابع در شروع برنامه — یک‌بار در Program فراخوانی می‌شود.</summary>
    public static void UseLocalizer(Func<string, string> localize) => _localize = localize;

    /// <summary>
    /// پیام ترجمه‌شده؛ با آرگومان، الگوی <c>{0}</c> پر می‌شود. اگر منابع وصل
    /// نباشند، همان متن فارسی قبلی (با همان پارامترها) برگردانده می‌شود.
    /// </summary>
    public static string Get(string key, params object[] args)
    {
        var clinic = _localize?.Invoke(key) ?? PersianFallbacks.GetValueOrDefault(key, key);
        return args.Length == 0 ? clinic : string.Format(clinic, args);
    }
}
