# تغییرات دیتابیس — راهنمای اجرا برای تیم

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

این سند دقیقاً می‌گوید برای هم‌گام‌کردن دیتابیس هر محیط با کد فعلی مخزن چه
تغییراتی لازم است، چطور اجرا شود، چطور برگردانده شود و بعدش چه چیزی را چک
کنیم. جایگزین [`PERSISTENCE.md`](./PERSISTENCE.md) نیست؛ آن سند قاعده‌های EF و
تاریخچهٔ مهاجرت‌هاست، این سند «کارِ روی سرور» است.

> ⚠️ **قاعده:** قبل از هر تغییری روی دیتابیس واقعی، پشتیبان بگیرید. هیچ‌کدام از
> تغییرات این سند داده‌ای را حذف نمی‌کند، ولی مهاجرت بدون پشتیبان ممنوع است
> ([`PERSISTENCE.md`](./PERSISTENCE.md) §۶).

## ۱) وضعیت لازم در برابر وضعیت سرور

| مورد | مقدار |
| --- | --- |
| نسخهٔ EF Core | `8.0.27` (نسخهٔ همهٔ ردیف‌های `__EFMigrationsHistory`) |
| تعداد مهاجرت‌ها در مخزن | **۲۶** مورد (`InitialCreate`، `A0`..`A22` شامل `A1b`، و `Finance`) |
| پنج مهاجرت آخر | `A18_SiteDefaultLanguage` → `A19_AdminCounterIndexes` → `A20_ProviderFeatured` → `A21_ArticleFullText` → `A22_FeaturedCompanyFarm` |
| تغییر لازم روی سرور | فقط **۵** مهاجرت تازه: A18، A19، A20، A21 و **A22** |

A18 تا A22 در ۲ دسامبر ۲۰۲۶ اضافه شده‌اند. هر دیتابیسی که پیش از این تاریخ
ساخته یا به‌روز شده، این پنج را ندارد.

## ۲) دقیقاً چه چیزی در دیتابیس عوض می‌شود

هیچ جدول یا ستونی حذف نمی‌شود؛ هیچ ردیفی تغییر نمی‌کند. فقط چهار ستون تازه با
مقدار پیش‌فرض (`SiteSettings.DefaultLanguage`، `ServiceProviders.IsFeatured`،
`Farms.IsFeatured`، `Companies.IsFeatured`)، پنج ایندکس و یک ایندکس Full-Text (A21).

### A18 — `20261202045721_A18_SiteDefaultLanguage`

یک ستون به جدول `SiteSettings` (جدول تک‌ردیفی تنظیمات سایت):

```sql
ALTER TABLE [SiteSettings] ADD [DefaultLanguage] nvarchar(2) NOT NULL DEFAULT N'fa';
```

- `NOT NULL` با پیش‌فرض `'fa'` → ردیف موجود بدون خطا مقدار `fa` می‌گیرد.
- نام قید پیش‌فرض را SQL Server خودش می‌سازد؛ یکسان‌نبودن نام بین محیط‌ها مهم نیست.
- حداکثر دو کاراکتر (`nvarchar(2)`) چون کد زبان است (`fa`, `en`).
- مقدار ذخیره‌شده باید در فهرست زبان‌های فعال باشد؛ وگرنه API خطای اعتبارسنجی
  `site.validation.defaultLanguageInvalid` برمی‌گرداند (قاعده در کد اعمال می‌شود،
  نه در دیتابیس).

### A19 — `20261202051435_A19_AdminCounterIndexes`

دو ایندکس فقط-خواندنی روی `Users`:

```sql
CREATE INDEX [IX_Users_IsActive] ON [Users] ([IsActive]);

CREATE INDEX [IX_Users_ProfileCompletedAt] ON [Users] ([ProfileCompletedAt])
    WHERE [ProfileCompletedAt] IS NULL;
```

- ایندکس دوم **فیلترشده** است چون شمارندهٔ «پروفایل تکمیل‌نشده» فقط ردیف‌های
  `NULL` را می‌شمارد؛ فیلتر حجم ایندکس را کوچک نگه می‌دارد.
- ایندکس اول بدون فیلتر است تا شمارش هر دو حالت (`IsActive` درست/نادرست) از
  همان مسیر بهینه عبور کند.
- ساخت ایندکس روی `Users` پرحجم چند ثانیه طول می‌کشد و در آن مدت قفل/کندی
  موقت دارد؛ در ساعت کم‌ترافیک اجرا شود.

### A20 — `20261202060426_A20_ProviderFeatured`

یک ستون و یک ایندکس روی `ServiceProviders` (پروفایل دامپزشک/مشاور/خدمات):

```sql
ALTER TABLE [ServiceProviders] ADD [IsFeatured] bit NOT NULL DEFAULT 0;

CREATE INDEX [IX_ServiceProviders_IsFeatured_RatingAverage]
    ON [ServiceProviders] ([IsFeatured], [RatingAverage]);
```

- `IsFeatured` یعنی «در فهرست دست‌چین ریل ویژه‌های خبرینو»؛ کاملاً جدا از
  `IsVerified` است. تأیید = نمایش عمومی، ویژه = حضور در آن ریل.
- پیش‌فرض `0` → بعد از مهاجرت **هیچ پروفایلی ویژه نیست** و ریل
  `/api/providers/featured` مثل قبل و بر اساس امتیاز پر می‌شود
  (`isCurated=false`). اولین «افزودن» در پنل ادمین حالت دست‌چین را روشن می‌کند.
- ایندکس ترکیبی چون کوئری ریل همیشه `IsFeatured` را فیلتر و بر اساس
  `RatingAverage` مرتب می‌کند.

### A21 — `20261202062839_A21_ArticleFullText`

ایندکس Full-Text روی `Articles(Title, Summary, Body)` — **بدون ستون تازه**:

```sql
IF (FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'ArticlesCatalog')
        EXEC(N'CREATE FULLTEXT CATALOG [ArticlesCatalog]');

    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'[Articles]'))
        EXEC(N'CREATE FULLTEXT INDEX ON [Articles] ([Title], [Summary], [Body])
            KEY INDEX [PK_Articles] ON [ArticlesCatalog] WITH CHANGE_TRACKING AUTO');
END
```

- اگر سرویس Full-Text نصب نباشد (`IsFullTextInstalled = 0`) مهاجرت **بی‌صدا رد
  می‌شود** و جست‌وجو مثل قبل با `LIKE` کار می‌کند؛ مهاجرت هرگز نصفه شکست
  نمی‌خورد.
- برای استفاده از ایندکس، پس از اعمال باید `Search__Enabled=true` شود؛ پیش‌فرض
  عمداً `false` است تا دیتابیس مهاجرت‌نشده خطای 7609 ندهد (ADR-026).
- `CREATE FULLTEXT INDEX` داخل تراکنش کاربر مجاز نیست؛ مهاجرت با
  `suppressTransaction` اجرا می‌شود و در SQL دستی هم باید بیرون از `BEGIN
  TRANSACTION` بماند.
- SQL Server word breaker اختصاصی فارسی ندارد؛ متن روی فاصله/نشانه شکسته
  می‌شود و مسیر کد از `CONTAINS` پیشوندی (`"واژه*"`) استفاده می‌کند تا جست‌وجوی
  نیمهٔ واژه هم کار کند.

### A22 — `20261202105956_A22_FeaturedCompanyFarm`

دو ستون و دو ایندکس روی `Farms` و `Companies` — همان الگوی A20 برای دو موجودیت
دیگر ریل «ویژه‌ها و برترین تأمین‌کنندگان»:

```sql
ALTER TABLE [Farms] ADD [IsFeatured] bit NOT NULL DEFAULT 0;

CREATE INDEX [IX_Farms_IsFeatured_IsActive]
    ON [Farms] ([IsFeatured], [IsActive]);

ALTER TABLE [Companies] ADD [IsFeatured] bit NOT NULL DEFAULT 0;

CREATE INDEX [IX_Companies_IsFeatured_Status]
    ON [Companies] ([IsFeatured], [Status]);
```

- ⚠️ **این مهاجرت جاافتادهٔ `e0decb9` است، نه یک انتخاب.** آن کامیت
  `Company.IsFeatured` و `Farm.IsFeatured` را به مدل اضافه کرد
  (`CompanyEntities.cs:108`، `FarmEntities.cs:53`) و دو مخزن و دو UseCase تازه
  ساخت، ولی `dotnet ef migrations add` اجرا نشد؛ `AppDbContextModelSnapshot`
  فقط سه `IsFeatured` داشت (`Ads`، `Products`، `ServiceProviders`).
- **نشانهٔ شکست روی سرور:** startup با `SqlException 207 — Invalid column name
  'IsFeatured'` در `DbInitializer.SeedDemoFarmsAsync` می‌مرد و API اصلاً گوش
  نمی‌دهد؛ اگر seed خاموش باشد، `GET /api/farms/directory` و
  `GET /api/companies` همان خطا را در زمان اجرا می‌دهند.
- پیش‌فرض `0` یعنی بعد از اعمال **هیچ شرکت/دامداری‌ای ویژه نیست** و ریل مثل
  قبل رفتار می‌کند؛ داده و ردیفی تغییر نمی‌کند.
- ایندکس‌ها ترکیبی‌اند چون کوئری ریل همیشه `IsFeatured` را فیلتر و با
  `IsActive`/`Status` مرتب می‌کند (`FarmRepository.cs:119`،
  `CompanyRepository.cs:68`).

## ۳) قبل از هر چیز: وضعیت فعلی سرور را بخوانید

در SSMS یا با `sqlcmd`:

```sql
SELECT [MigrationId], [ProductVersion]
FROM [__EFMigrationsHistory]
ORDER BY [MigrationId];
```

انتظار: **۲۶** ردیف و آخرین ردیف‌ها `A18` → `A19` → `A20` → `A21` → `A22`.

اگر A18..A22 در فهرست نیستند، مهاجرت اعمال نشده است — حتی اگر ستون/ایندکس
دستی ساخته شده باشد. **فهرست `__EFMigrationsHistory` مرجع است، نه ساختار
جداول.**

همچنین برای دیدن اقلام باقی‌مانده (اگر از مسیر دستی استفاده کرده‌اید):

```sql
SELECT name FROM sys.columns
WHERE object_id = OBJECT_ID('SiteSettings') AND name = 'DefaultLanguage';

SELECT name FROM sys.columns
WHERE COLUMN_NAME = 'IsFeatured'
  AND object_id IN (OBJECT_ID('ServiceProviders'), OBJECT_ID('Farms'),
                    OBJECT_ID('Companies'));

SELECT name FROM sys.indexes
WHERE name IN ('IX_Users_IsActive', 'IX_Users_ProfileCompletedAt',
               'IX_ServiceProviders_IsFeatured_RatingAverage',
               'IX_Farms_IsFeatured_IsActive',
               'IX_Companies_IsFeatured_Status');
```

## ۴) روش ۱ — Docker Compose (مهاجرت خودکار، کم‌زحمت‌ترین)

`Program.cs` وقتی `Database:MigrateOnStartup=true` باشد، در بالا آمدن سرویس
`DbInitializer.MigrateAsync()` را صدا می‌زند (فقط مهاجرت‌های اعمال‌نشده).

```bash
cd deploy
docker compose up -d --build api
docker compose logs -f api
```

- مقدار پیش‌فرض Compose است `${MIGRATE_ON_STARTUP:-true}`؛ اگر در `deploy/.env`
  مقدار `false` گذاشته شده، موقتاً `true` کنید.
- بعد از اعمال موفق، طبق [`../../docs/DEPLOYMENT.md`](../../docs/DEPLOYMENT.md)
  آن را به `false` برگردانید (در تولید، مهاجرت باید در مرحلهٔ استقرار انجام شود).
- در **Production** اگر مهاجرت شکست بخورد، برنامه بالا می‌ماند و فقط لاگ
  `Fatal` می‌نویسد تا `/health` وضعیت را گزارش کند؛ پس فقط «سرویس بالا آمد»
  کافی نیست — بخش ۷ را چک کنید.

## ۵) روش ۲ — `dotnet ef` (سرور با SDK دات‌نت)

```bash
cd backend
export ConnectionStrings__DefaultConnection="Server=<host>;Database=ClinicDb;User Id=<user>;Password=<pass>;TrustServerCertificate=True"
dotnet ef database update \
  --project 3.Infrastructure/Clinic.Infrastructure \
  --startup-project 4.EndPoints/Clinic.API
```

روی Windows PowerShell، خط `export` را با این جایگزین کنید:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=<host>;Database=ClinicDb;User Id=<user>;Password=<pass>;TrustServerCertificate=True'
```

این دستور idempotent است: اگر همهٔ مهاجرت‌ها اعمال شده باشند، هیچ کاری نمی‌کند.

## ۶) روش ۳ — SQL دستی (بدون SDK و بدون Docker)

اگر فقط دسترسی SQL دارید، هر چهار مهاجرتِ تراکنش‌پذیر را با هم و داخل یک تراکنش
اجرا کنید و ردیف‌های تاریخچه را هم بنویسید (وگرنه اجرای بعدی `dotnet ef` سراغ
همان مهاجرت می‌رود و با خطای «ستون از قبل وجود دارد» شکست می‌خورد):

```sql
BEGIN TRANSACTION;

ALTER TABLE [SiteSettings]
    ADD [DefaultLanguage] nvarchar(2) NOT NULL DEFAULT N'fa';

CREATE INDEX [IX_Users_IsActive] ON [Users] ([IsActive]);

CREATE INDEX [IX_Users_ProfileCompletedAt] ON [Users] ([ProfileCompletedAt])
    WHERE [ProfileCompletedAt] IS NULL;

ALTER TABLE [ServiceProviders] ADD [IsFeatured] bit NOT NULL DEFAULT 0;

CREATE INDEX [IX_ServiceProviders_IsFeatured_RatingAverage]
    ON [ServiceProviders] ([IsFeatured], [RatingAverage]);

ALTER TABLE [Farms] ADD [IsFeatured] bit NOT NULL DEFAULT 0;

CREATE INDEX [IX_Farms_IsFeatured_IsActive]
    ON [Farms] ([IsFeatured], [IsActive]);

ALTER TABLE [Companies] ADD [IsFeatured] bit NOT NULL DEFAULT 0;

CREATE INDEX [IX_Companies_IsFeatured_Status]
    ON [Companies] ([IsFeatured], [Status]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261202045721_A18_SiteDefaultLanguage', N'8.0.27');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261202051435_A19_AdminCounterIndexes', N'8.0.27');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261202060426_A20_ProviderFeatured', N'8.0.27');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261202105956_A22_FeaturedCompanyFarm', N'8.0.27');

COMMIT TRANSACTION;

-- A21 باید بیرون از تراکنش بماند (CREATE FULLTEXT INDEX).
IF (FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'ArticlesCatalog')
        EXEC(N'CREATE FULLTEXT CATALOG [ArticlesCatalog]');

    IF NOT EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'[Articles]'))
        EXEC(N'CREATE FULLTEXT INDEX ON [Articles] ([Title], [Summary], [Body])
            KEY INDEX [PK_Articles] ON [ArticlesCatalog] WITH CHANGE_TRACKING AUTO');
END

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261202062839_A21_ArticleFullText', N'8.0.27');
```

- `ProductVersion` باید با نسخهٔ EF پروژه (`8.0.27`) هم‌خوان باشد.
- اگر ستون/ایندکس از قبل هست، دستور در همان تراکنش خطا می‌دهد و هیچ‌چیز
  اعمال نمی‌شود — ابتدا بخش ۳ را چک کنید.

## ۷) بازگشت (Rollback)

با `dotnet ef` (ساده‌ترین و هم‌خوان با تاریخچه):

```bash
dotnet ef database update A17_ChecklistActions \
  --project 3.Infrastructure/Clinic.Infrastructure \
  --startup-project 4.EndPoints/Clinic.API
```

معادل دستی (بازگشت A21 بیرون از تراکنش، چون دستور Full-Text است):

```sql
IF EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'[Articles]'))
    EXEC(N'DROP FULLTEXT INDEX ON [Articles]');

IF EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'ArticlesCatalog')
    EXEC(N'DROP FULLTEXT CATALOG [ArticlesCatalog]');

BEGIN TRANSACTION;
DROP INDEX [IX_Companies_IsFeatured_Status] ON [Companies];
ALTER TABLE [Companies] DROP COLUMN [IsFeatured];
DROP INDEX [IX_Farms_IsFeatured_IsActive] ON [Farms];
ALTER TABLE [Farms] DROP COLUMN [IsFeatured];
DROP INDEX [IX_ServiceProviders_IsFeatured_RatingAverage] ON [ServiceProviders];
ALTER TABLE [ServiceProviders] DROP COLUMN [IsFeatured];
DROP INDEX [IX_Users_ProfileCompletedAt] ON [Users];
DROP INDEX [IX_Users_IsActive] ON [Users];
ALTER TABLE [SiteSettings] DROP COLUMN [DefaultLanguage];
DELETE FROM [__EFMigrationsHistory]
WHERE [MigrationId] IN (
    N'20261202045721_A18_SiteDefaultLanguage',
    N'20261202051435_A19_AdminCounterIndexes',
    N'20261202060426_A20_ProviderFeatured',
    N'20261202062839_A21_ArticleFullText',
    N'20261202105956_A22_FeaturedCompanyFarm');
COMMIT TRANSACTION;
```

⚠️ بازگشت A20/A22 **فهرست دست‌چین ویژه‌های خبرینو را پاک می‌کند** (ریل به حالت
خودکار برمی‌گردد) و **API با کد فعلی بالا نمی‌آید**: مدل `Company.IsFeatured` و
`Farm.IsFeatured` را می‌خواهد و بدون ستون، seed با `SqlException 207` می‌مرد.
بازگشت A18 ستون را حذف می‌کند و **زبان پیش‌فرض انتخاب‌شده در پنل ادمین از بین
می‌رود**؛ بعد از بازگشت، کد قدیمی دوباره مقدار پیش‌فرض `fa` را می‌بیند.

## ۸) بعد از اجرا — چک نهایی

| چک | انتظار |
| --- | --- |
| `SELECT COUNT(*) FROM [__EFMigrationsHistory]` | `26` |
| `GET /health` | `200` و `database: "up"` |
| `GET /api/site/config` | فیلد `defaultLanguage` با مقدار `fa` (یا مقدار ذخیره‌شده) |
| پنل ادمین → تنظیمات سایت → ذخیره | بدون خطا؛ پس از رفرش مقدار زبان پیش‌فرض می‌ماند |
| داشبورد ادمین | بارگذاری بدون خطا (ایندکس‌های A19 روی همین شمارنده‌ها اثر دارند) |
| `GET /api/providers/featured` | `items` (پیش‌فرض ۶ مورد) + `isCurated: false` — یعنی ستون A20 خالی و ریل در حالت خودکار |
| `SELECT COUNT(*) FROM sys.columns WHERE COLUMN_NAME='IsFeatured'` | `5` (`Ads`، `Products`، `ServiceProviders`، و دو مورد تازهٔ A22: `Farms`، `Companies`) |
| `GET /api/farms/directory` و `GET /api/companies` | `200` — بدون A22 روی دیتابیس مهاجرت‌نشده این دو `SqlException 207` می‌دهند |
| پنل ادمین → مدیریت خبرینو → ویژه‌ها | «افزودن به ویژه‌ها» کار می‌کند و بعد از افزودن، `isCurated: true` می‌شود |
| `SELECT COUNT(*) FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID('Articles')` | `1`، یا `0` اگر سرویس Full-Text نصب نیست (در این حالت `Search:Enabled` را روشن نکنید) |

اگر `/health` مقدار `degraded` داد، اول رشتهٔ اتصال و سپس تاریخچهٔ مهاجرت را چک
کنید.

### ⚠️ تلهٔ A21: «اعمال شد» یعنی «اجرا شد»، نه «اینکس ساخت»

متن A21 شرط `IF (FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1)` دارد تا
روی نمونه‌های بدون سرویس Full-Text شکست نخورد. نتیجهٔ جانبی‌اش خطرناک است:

- مهاجرت اجرا و در `__EFMigrationsHistory` **ثبت می‌شود**، حتی اگر بدنهٔ `IF`
  اصلاً اجرا نشده باشد و **هیچ ایندکسی ساخته نشود**.
- چون ثبت شده، `dotnet ef database update` دیگر هرگز آن را اجرا نمی‌کند.
  اگر **بعداً** سرویس Full-Text روی همان نمونه نصب شود، ایندکس ساخته نمی‌ماند و
  `Search__Enabled=true` خطای ۷۶۰۹ می‌دهد — با وجود اینکه تاریخچه می‌گوید A21
  اعمال شده.

**چک واقعی (تاریخچه کافی نیست):**

```sql
SELECT FULLTEXTSERVICEPROPERTY('IsFullTextInstalled');  -- 0 = سرویس نصب نیست
SELECT COUNT(*) FROM sys.fulltext_indexes
WHERE object_id = OBJECT_ID('Articles');                -- 0 = ایندکس نیست
```

**رفع بعد از نصب سرویس Full-Text** (بیرون از تراکنش؛ لازم نیست مهاجرت تازه‌ای
به مخزن اضافه شود، فقط همین یک‌بار اجرا و در ADR/DEPLOYMENT ثبتش کن):

```sql
IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'ArticlesCatalog')
    EXEC(N'CREATE FULLTEXT CATALOG [ArticlesCatalog]');

CREATE FULLTEXT INDEX ON [Articles] ([Title], [Summary], [Body])
    KEY INDEX [PK_Articles] ON [ArticlesCatalog] WITH CHANGE_TRACKING AUTO;
```

تا وقتی ایندکس وجود ندارد، جست‌وجو روی همان `LIKE '%term%'` می‌ماند
(`ContentRepository.cs:104-106`) — یعنی ادعای «رفع جست‌وجوی کند» در ADR-026
فقط روی سروری معتبر است که این چک‌ها سبز باشند.

## ۹) پاک‌کردن و ساخت مجدد کامل (فقط سرور تست/دمو)

اگر محیط تستی است و می‌خواهید دیتابیس از صفر با آخرین مهاجرت‌ها و دادهٔ نمونه
ساخته شود:

```powershell
.\deploy\reset-db.ps1 -DryRun   # اول فقط نمایش می‌دهد چه می‌کند
.\deploy\reset-db.ps1           # سپس اجرای واقعی (تأیید تایپی RESET لازم است)
```

⚠️ این اسکریپت volume دیتابیس را حذف می‌کند: **همهٔ کاربران، محتوا و آپلودهای
ثبت‌شده در دیتابیس از بین می‌رود** و دادهٔ نمونه جایش می‌آید. روی دیتابیس واقعی
اجرا نکنید. جزئیات رفتار اسکریپت:

1. `docker compose down -v` — کانتینرها و volume دیتابیس حذف می‌شوند.
2. `docker compose up -d sqlserver` — دیتابیس خالی، تا `healthy` صبر می‌کند.
3. `docker compose up -d --build api` با `MIGRATE_ON_STARTUP=true` — هر ۲۶
   مهاجرت از صفر اجرا می‌شوند.
4. یک کانتینر **یک‌بارمصرف** با `ASPNETCORE_ENVIRONMENT=Staging` و
   `Database__AllowSeedOutsideDevelopment=true` و `Database__SeedOnStartup=true`
   که فقط دادهٔ نمونه را می‌ریزد (چون Seed در Production عمداً بلاک است)،
   بعد از پایان متوقف و حذف می‌شود.
5. `docker compose up -d --build` — بالا آمدن نهایی با تنظیمات عادی (Production،
   Seed خاموش).

### اگر استقرار IIS است (بدون Docker)

`reset-db.ps1` فقط برای استقرار Compose است. روی SQL Server/IIS:

```sql
-- همهٔ اتصال‌ها را قطع و دیتابیس را حذف می‌کند (بازگشت‌ناپذیر)
ALTER DATABASE [ClinicDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
DROP DATABASE [ClinicDb];
```

سپس هر ۲۶ مهاجرت را از صفر بسازید و یک‌بار Seed را اجرا کنید:

```powershell
cd backend
$env:ConnectionStrings__DefaultConnection = 'Server=.\SQLEXPRESS;Database=ClinicDb;Integrated Security=True;TrustServerCertificate=True'
dotnet ef database update --project 3.Infrastructure/Clinic.Infrastructure --startup-project 4.EndPoints/Clinic.API

# دادهٔ نمونه (یک‌بار؛ بعد از بالا آمدن سرور با Ctrl+C ببندید)
$env:ASPNETCORE_ENVIRONMENT = 'Staging'
$env:Database__SeedOnStartup = 'true'
$env:Database__AllowSeedOutsideDevelopment = 'true'
$env:Seed__AdminEmail = 'admin@example.com'
$env:Seed__AdminPassword = 'Admin@12345'
dotnet run --project 4.EndPoints/Clinic.API
```

⚠️ متغیرهای بالا را بعد از پایان در همان پنجره پاک کنید (یا پنجره را ببندید)؛
وگرنه اجرای بعدی دوباره Seed می‌زند (idempotent است، ولی دادهٔ نمونه را به
محیط تولیدی برمی‌گرداند).

## ۱۰) تله‌های شناخته‌شده

- **`Seed:AdminEmail` در `appsettings.json` خالی است** و `Program.cs` فقط مقدار
  `null` را با پیش‌فرض عوض می‌کند؛ پس اگر Seed را با تنظیمات پیش‌فرض اجرا کنید،
  مدیر با ایمیل خالی ساخته می‌شود. همیشه `Seed__AdminEmail` و
  `Seed__AdminPassword` را صریح بدهید (اسکریپت `reset-db.ps1` همین کار را می‌کند).
- **Seed در Production بلاک است** (`DbInitializer.IsSeedAllowed`): فقط
  `Development`، یا محیط غیرتولیدی همراه `Database:AllowSeedOutsideDevelopment=true`.
- **`__EFMigrationsHistory` مرجع است:** اگر SQL را دستی اجرا کردید و ردیف
  تاریخچه را ننوشتید، کد فکر می‌کند مهاجرت اعمال نشده و اجرای بعدی شکست می‌خورد.
- **`dotnet ef database update` بدون `--project/--startup-project`** ممکن است
  پروژهٔ اشتباه را هدف بگیرد؛ همیشه هر دو سوئیچ را بدهید (مسیر کامل در
  [`README.md`](./README.md)).
- **`MultipleActiveResultSets=true`** در رشتهٔ اتصال فعلی هست؛ اگر تیم آن را
  حذف کرد، روی کوئری‌های ترتیبی تست دود لازم است (به [`PERSISTENCE.md`](./PERSISTENCE.md)
  مراجعه شود).