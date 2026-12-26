# استقرار

> ⚠️ **یادداشت دامنه:** این سند از قالب تیمی (نمونهٔ «دام و طیور») به ارث رسیده و ممکن است هنوز مثال/نام‌های آن دامنه را داشته باشد. قواعد چارچوب معتبرند؛ اما برای دامنهٔ **کلینیک** مراجع معتبر `docs/clinic-app-plan.md` و `docs/PROJECT-DOCUMENT.md` هستند.

سرور مرجع این پروژه **IIS** است (بخش ۶، «استقرار روی IIS»)؛ Docker Compose
یک مسیر جایگزین است (بخش‌های ۱ تا ۵). در هر دو حالت، پیش از بهره‌برداری
واقعی بخش «چک‌لیست تولید» را کامل کن.

## ۱) پیش‌نیاز

- Docker + Compose v2
- دامنه و گواهی TLS (برای تولید)
- رمز قوی برای `sa` و کلید تصادفی JWT

## ۲) اجرا

```powershell
Copy-Item deploy/.env.example deploy/.env
# مقادیر را عوض کن

docker compose -f deploy/docker-compose.yml --env-file deploy/.env up -d --build
docker compose -f deploy/docker-compose.yml ps
```

- وب: `http://localhost:8088`
- API از طریق Nginx: `/api`
- سلامت: `http://localhost:8088/health`

بار اول `Database__MigrateOnStartup=true` است تا DB ساخته شود. **بعد از
استقرار آن را `false` کن** و مهاجرت را مرحلهٔ جداگانه کن.

## ۳) اجزا

| سرویس | تصویر/فایل | نکته |
| --- | --- | --- |
| `sqlserver` | `mssql/server:2022` | volume ماندگار `mssql-data` |
| `api` | `deploy/backend.Dockerfile` | context ریشهٔ مخزن؛ پورت داخلی ۸۰۸۰، کاربر غیر root |
| `web` | `deploy/front.Dockerfile` + `nginx.conf` | context ریشهٔ مخزن؛ SPA + پروکسی `/api` |

## ۴) تولید واقعی — چک‌لیست

- [ ] TLS: Nginx/Ingress با گواهی معتبر؛ `Https__Redirect` منطقی
- [ ] `Jwt__Key` تصادفی و در Secret Manager
- [ ] `MSSQL_SA_PASSWORD` قوی؛ بهتر: کاربر DB جدا با حداقل دسترسی
- [ ] `Database__SeedOnStartup=false` (پیش‌فرض compose همین است)
- [ ] `Database__MigrateOnStartup=false` بعد از اولین اجرا
- [ ] `Cors__AllowedOrigins__0` دقیقاً دامنهٔ واقعی
- [ ] `Swagger` خاموش (خودکار در Production)
- [ ] پشتیبان‌گیری volume + آزمون بازیابی
- [ ] محدودیت منابع (CPU/RAM) و `restart` policy
- [ ] لاگ متمرکز (stdout → جمع‌آوری‌کننده) و هشدار ۵۰۰/۴۲۹
- [ ] `npm audit` و `dotnet list package --vulnerable` سبز
- [ ] بازبینی `KNOWN PROXIES` بک‌اند مطابق آدرس Nginx

## ۵) نکات فنی

- Nginx مسیر `/api/` را بدون بازنویسی به `api:8080` می‌فرستد؛ بک‌اند مسیرها
  را با `/api` می‌شناسد.
- IP واقعی کاربر با `X-Forwarded-For` می‌رسد؛ برای rate limit درست،
  `ForwardedHeaders:KnownNetworks` را با زیرشبکهٔ ثابت Compose
  (`172.28.0.0/24`) پر کن. Nginx فقط `$remote_addr` را می‌فرستد و
  `ForwardLimit=1` است. `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` فقط
  وقتی امن است که پورت `api` هرگز منتشر نشود.
- CSP در `nginx.conf` تنظیم شده؛ اگر CDN/فونت خارجی اضافه کردی، آن را
  به‌روز کن.
- سقف بدنهٔ درخواست در `nginx.conf` با `client_max_body_size 130m` ست شده
  (پیش‌فرض Nginx یک مگابایت است و آپلود بزرگ‌تر را با ۴۱۳ رد می‌کرد). این عدد
  باید با `Storage:MaxRequestBytes` بک‌اند و `requestLimits` در
  `deploy/iis/web.config` یکی بماند.
- `front.Dockerfile` آرگومان `VITE_API_URL` را در زمان build می‌گیرد؛ تغییر
  آدرس API نیاز به rebuild دارد.

## ۶) استقرار روی IIS (مسیر اصلی)

### پیش‌نیاز روی سرور

1. **IIS** با نقش Web Server (استاتیک + فشرده‌سازی).
2. **ASP.NET Core 8 Hosting Bundle** — بدون آن ANCM وجود ندارد و سایت بک‌اند بالا نمی‌آید.
3. **URL Rewrite Module** + **Application Request Routing (ARR)** و فعال‌کردن پروکسی:

   ```powershell
   appcmd set section:system.webServer/proxy/enabled:true
   appcmd set config /section:system.webServer/proxy /useWebSocket:true /commit:apphost  (برای عبور SignalR از ARR روی /hubs)
   ```

4. **SQL Server** قابل‌دسترس از سرور (رشتهٔ اتصال را آماده داشته باش).

### تولید خروجی

در ماشین توسعه (نیاز به Node و .NET 8 SDK):

```powershell
.\deploy\publish-iis.ps1 -ConnectionString 'Server=.;Database=ClinicDb;Integrated Security=True;TrustServerCertificate=True'
```

خروجی:

| مسیر | محتوا | ریشهٔ کدام سایت |
| --- | --- | --- |
| `deploy/out/web` | `front/dist` + `web.config` | سایت فرانت |
| `deploy/out/api` | `dotnet publish` + `.env` | سایت بک‌اند |

اسکریپت `VITE_API_URL=/api` را در زمان build ست می‌کند تا فرانت هم‌مبدأ
بماند و نیازی به CORS نباشد. اگر `-ConnectionString` ندادی، رشتهٔ اتصال
را دستی در `deploy/out/api/.env` بگذار (بدون آن، برنامه به رشتهٔ اتصال
`appsettings.json` می‌افتد). اسکریپت برای اولین بار یک `Jwt__Key` تصادفی
می‌سازد (چاپ نمی‌شود؛ در همان فایل `.env` می‌ماند).

### محیط اجرا (Staging / Production)

محیط را اسکریپت در `<aspNetCore>` فایل `web.config` سایت بک‌اند ست می‌کند،
چون `ASPNETCORE_ENVIRONMENT` داخل `.env` اثر ندارد (محیط پیش از خواندن
config تعیین می‌شود).

| محیط | پیش‌فرض | Seed | توضیح |
| --- | --- | --- | --- |
| `Staging` | ✔ | روشن | سرور تست کارفرما؛ دادهٔ demo ساخته می‌شود |
| `Production` | | خاموش | گارد `ProductionConfigurationValidator` بالا نمی‌آید اگر seed روشن یا CORS خالی باشد |

- Seed بیرون از `Development` فقط با `Database:AllowSeedOutsideDevelopment=true`
  اجرا می‌شود (گارد دوم در `DbInitializer`)؛ اسکریپت این کلید را برای
  Staging خودکار می‌نویسد و هرگز در Production نمی‌نویسد.
- برای بهره‌برداری واقعی:

  ```powershell
  .\deploy\publish-iis.ps1 -AspNetEnvironment Production `
    -PublicOrigin https://<دامنه> -ConnectionString '<رشتهٔ اتصال>' -ForceEnv
  ```

- اگر SQL Server گواهی self-signed دارد (محیط تست)، `TrustServerCertificate=True`
  را در رشتهٔ اتصال بگذار.

### راه‌اندازی سایت‌ها (PowerShell مدیر)

```powershell
# سایت بک‌اند — فقط لوکال‌هاست؛ از بیرون دیده نمی‌شود
appcmd add site /name:clinic-api `
  /bindings:http://127.0.0.1:7000 `
  /physicalPath:"C:\inetpub\clinic\api"

# سایت فرانت — عمومی؛ /api و /health را پروکسی می‌کند
appcmd add site /name:clinic `
  /bindings:http/*:8088: `
  /physicalPath:"C:\inetpub\clinic\web"

appcmd set apppool /name:DefaultAppPool /managedRuntimeVersion:""
appcmd set site /name:clinic /applicationDefaults.applicationPool:DefaultAppPool
appcmd set site /name:clinic-api /applicationDefaults.applicationPool:DefaultAppPool
```

- مدل هاست `InProcess` است (خروجی `dotnet publish` در web.config)؛ پول‌اپ باید
  `No Managed Code` باشد (همان `managedRuntimeVersion:""`).
- `deploy/out/web/web.config` خودش قواعد را دارد: پروکسی `/api` و `/health`
  به `127.0.0.1:7000`، fallback به `index.html`، هدرهای امنیتی و کش `assets`.
  معادل `nginx.conf` است؛ هر تغییر در یکی باید در دیگری هم اعمال شود.

### بعد از اولین اجرا

1. باز کردن `http://<سرور>:8088/health` → باید پاسخ سالم از بک‌اند بیاید
   (یعنی پروکسی کار می‌کند).
2. **ورود مدیر:** `http://<سرور>:8088/admin-login` با
   `admin@example.com` و رمز `Admin@12345` (از `deploy/out/api/.env`).
   این مسیر فقط برای حساب مدیریت/پشتیبان است؛ کاربران عادی رمز ندارند.
3. **تست نقش‌ها با OTP (فقط Staging):** اسکریپت
   `Otp__ExposeCodeInResponse=true` را در `.env` می‌نویسد و کد تأیید زیر فرم
   `/login` نمایش داده می‌شود. شماره‌های دموی Seed:

   | شماره | نقش |
   | --- | --- |
   | `09120000001` | مدیر (admin) |
   | `09120000002` | منشی/پذیرش (receptionist) |
   | `09120000003` | پزشک (doctor) |
   | `09120000004` | پرستار (nurse) |
   | `09120000005` | صندوق‌دار (cashier) |
   | `09120000006` | حسابدار (accountant) |

   > ⚠️ نمایش کد در Staging یعنی هر کسی با هر شماره‌ای می‌تواند وارد شود؛
   > فقط روی سرور تست با دسترسی محدود (IP/VPN) استفاده شود. خروجی Production
   > اسکریپت این کلید را `false` می‌نویسد و بک‌اند هم در Production هرگز کد را
   > برنمی‌گرداند. شمارهٔ جدید (غیر از فهرست بالا) حساب بیمار بدون نقش می‌سازد
   > و به پنل نمی‌رود (به `/me` می‌رود).
4. برای پاک‌کردن دادهٔ demo در اجراهای بعدی: `Database__SeedOnStartup=false`
   و `Database__AllowSeedOutsideDevelopment=false` در `deploy/out/api/.env`.
   مهاجرت idempotent است و روشن بماند.
5. سقف آپلود: `deploy/iis/web.config` و خروجی API هر دو روی
   `maxAllowedContentLength=136314880` (۱۳۰MB) تنظیم می‌شوند؛ اگر سقف API را
   عوض کردی، این دو فایل را هم به‌روز کن.

### نکات IIS

- **IP واقعی کاربر:** ARR هدر `X-Forwarded-For` را می‌فرستد و چون پروکسی از
  خود سرور (loopback) می‌آید، `KnownProxies` پیش‌فرض ASP.NET Core آن را
  می‌پذیرد؛ برای پروکسی بیرونی باید `ForwardedHeaders:KnownProxies` در
  `appsettings.json` را پر کنی.
- **TLS:** گواهی را روی بایندینگ سایت فرانت بگذار و `Https:Redirect` را روی
  بک‌اند خاموش بگذار (ریدایرکت را IIS انجام می‌دهد).
- **دسترسی پوشه‌ها:** هویت اپ‌پول به پوشهٔ `out/api` خواندن و به
  `out/api/uploads` (آپلود) نوشتن نیاز دارد؛ گواهی/لاگ هم بنویس.
- **پشتیبان‌گیری:** دیتابیس SQL Server + پوشهٔ `uploads`.
- **Swagger** در Production خاموش است (خودکار).
- **کامنت XML:** در `web.config` داخل کامنت از دو خط تیرهٔ پشت‌سرهم استفاده
  نکنید؛ IIS خطای 500.19 می‌دهد. جداکننده‌ها را با `=` بنویسید.
- **کش `index.html`:** بلوک `location path="index.html"` در IIS خطای 500.19
  می‌داد و حذف شده است؛ کش صفحهٔ اصلی به پیش‌فرض IIS واگذار شده (فایل‌های
  هش‌دار `assets` همچنان یک‌ساله کش می‌شوند).
- **سلامت:** `/health` و `/health/live` هر دو از سایت فرانت به بک‌اند پروکسی
  می‌شوند؛ `/health/live` برای liveness probe.
- **بررسی پس از استقرار:** `http://<host>:8088/health` باید
  `database:"up"` بدهد، سپس ورود ادمین از `/admin-login` و بارگذاری یک صفحهٔ
  داده‌محور (مثل `/clinic/reports`) را ببینید.

### پیکربندی AI (تخمین مدت ویزیت) و پیامک

- **AI (Qwen/DeepSeek):** در `.env` سایت بک‌اند، `Ai__Enabled=true` را با
  `Ai__ApiKey` و `Ai__BaseUrl` و `Ai__Model` پر کن. هر دو سازگار با OpenAI‌اند:
  - DeepSeek → `Ai__BaseUrl=https://api.deepseek.com/v1`، `Ai__Model=deepseek-chat`
  - Qwen (DashScope حالت سازگار) → `Ai__BaseUrl=https://dashscope.aliyuncs.com/compatible-mode/v1`، `Ai__Model=qwen-plus`
  - فقط **شکایت/گروه سنی** به مدل می‌رود؛ هرگز نام/موبایل/شناسهٔ بیمار.
  - اگر خاموش/بدون کلید/خطا/تایم‌اوت باشد، بک‌اند بی‌صدا به **fallback غیر-AI**
    (میانگین متحرک مدت ویزیت، `QueueEstimator`) برمی‌گردد — صف هرگز بلاک نمی‌شود.
- **پیامک (ملی‌پیامک):** `Sms__Melipayamak__Enabled=true` + `Username`/`Password`/`LineNumber`
  در `.env`. بدون کلید، ارسال روی Noop/لاگ می‌ماند و در Staging کد OTP در پاسخ
  برمی‌گردد.
- **رمزگذاری `.env`:** این فایل شامل کلید است؛ خارج از `inetpub` نگه‌دار یا
  دسترسی NTFS را به هویت اپ‌پول محدود کن. در git نیاید.
- **دامنه روی پورت ۸۰:** برای سرو `http://example.com`، سایت `Default Web Site`
  را stop کنید، بایندینگ `*:80` آن را بردارید و `http://*:80` را به سایت
  برنامه اضافه کنید. اگر چند سایت روی ۸۰ دارید، به‌جای بایندینگ بدون هاست از
  `HostHeader` استفاده کنید.
- **DNS:** برای دامنهٔ واگذارشده، zone اصلی و رکوردهای `A`/`NS` را روی همان
  سرور بسازید؛ چون NS داخل دامنه است، در پنل registrar رکورد glue با IP سرور
  هم لازم است. اسکریپت نمونه: [`deploy/setup-dns.ps1`](../deploy/setup-dns.ps1).

## ۷) بدون IIS (Docker یا لینوکس)

بخش‌های ۱ تا ۵ همین سند (Docker Compose + Nginx) مسیر جایگزین است؛ خروجی
`deploy/publish-iis.ps1` و `deploy/iis/web.config` فقط برای مسیر IIS کاربرد دارند.
