using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;
using Clinic.API.Authorization;
using Clinic.API.Common;
using Clinic.API.Common.Converters;
using Clinic.API.Localization;
using Clinic.API.Middleware;
using Clinic.Application.Common.Helpers;
using Clinic.Application.DependencyInjection;
using Clinic.Application.Features.Auth.Validators;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Infrastructure.DependencyInjection;
using Clinic.Infrastructure.Persistence;
using Clinic.Infrastructure.Features.Auth.Services;

/*
  ============================================================================
  Program.cs — نقطهٔ ورود API
  ----------------------------------------------------------------------------
  ترتیب بخش‌ها عمدی است و هر بخش دلیل دارد. قبل از تغییر ترتیب، مستند
  backend/docs/SECURITY.md را بخوان؛ ترتیب Middleware بخشی از مدل امنیتی است.
  ============================================================================
*/

var builder = WebApplication.CreateBuilder(args);

/* ⚠️ هدر Server: Kestrel خودش آن را در پایان پاسخ اضافه می‌کند و حذف آن در
   Middleware اثر ندارد. برای حذف واقعی باید در سطح سرور خاموش شود. */
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

// ---------------------------------------------------------------------------
// 0) تنظیمات محلی از .env — پیش از هر خواندن پیکربندی
// ---------------------------------------------------------------------------
var envFilePath = EnvFile.LoadIfExists(builder.Configuration, builder.Environment.ContentRootPath);

// ---------------------------------------------------------------------------
// 1) لاگ ساخت‌یافته (Serilog)
// ---------------------------------------------------------------------------
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithEnvironmentName()
    .Enrich.WithThreadId()
    .WriteTo.Console(outputTemplate:
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] ({CorrelationId}) {Message:lj}{NewLine}{Exception}")
    .WriteTo.File("logs/app-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14,
        shared: true,
        outputTemplate:
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] ({CorrelationId}) {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

builder.Host.UseSerilog();

try
{
    Log.Information("Starting Clinic API... (env file: {EnvFile})", envFilePath ?? "not found");

    // -----------------------------------------------------------------------
    // 2) اعتبارسنجی پیکربندی — در تولید، تنظیم ناامن باعث توقف می‌شود
    // -----------------------------------------------------------------------
    ProductionConfigurationValidator.Validate(builder.Configuration, builder.Environment);

    var jwtKey = builder.Configuration["Jwt:Key"];

    /* ⚠️ ابزار `dotnet ef` هنگام ساخت migration همین Program را اجرا می‌کند
       ولی برنامه را بالا نمی‌آورد. بدون این گارد، هر migration add/fail
       با پیام «کلید تنظیم نشده» شکست می‌خورد و توسعه‌دهنده فکر می‌کند
       مهاجرت خراب است. کلید جایگزین فقط در همین حالت استفاده می‌شود. */
    if (EF.IsDesignTime && string.IsNullOrWhiteSpace(jwtKey))
        jwtKey = new string('d', 64);

    /* ⚠️ «تنظیم‌نشده» و «کوتاه» دو خطای متفاوت‌اند. پیش‌فرض appsettings.json
       رشتهٔ خالی است (نه null)، پس فقط IsNullOrWhiteSpace هر دو را می‌گیرد. */
    if (!EF.IsDesignTime && string.IsNullOrWhiteSpace(jwtKey))
    {
        throw new InvalidOperationException(
            $"""
             Jwt:Key تنظیم نشده است.

             ⚠️ appsettings.json عمداً مقدار خالی دارد (تا سرّی در مخزن نباشد).
             • فایل .env پیدا شد: {envFilePath ?? "خیر — از backend/.env بساز"}
             • راه‌حل: در backend/.env این خط را بگذارید (حداقل ۳۲ کاراکتر):
                   Jwt__Key=<یک-کلید-تصادفی-حداقل-۳۲-کاراکتری>
             """);
    }

    if (!EF.IsDesignTime && jwtKey!.Length < 32)
        throw new InvalidOperationException(
            $"Jwt:Key باید حداقل ۳۲ کاراکتر باشد (طول فعلی: {jwtKey.Length}).");

    // -----------------------------------------------------------------------
    // 3) لایه‌ها
    // -----------------------------------------------------------------------
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // -----------------------------------------------------------------------
    // 3.0.1) SignalR برای صف زنده — انتزاع IQueueNotifier به پیادهٔ هابی وصل می‌شود
    // -----------------------------------------------------------------------
    builder.Services.AddSignalR();
    builder.Services.AddScoped<Clinic.Core.Interfaces.Services.IQueueNotifier, Clinic.API.Common.QueueNotifier>();

    // -----------------------------------------------------------------------
    // 3.1) زبان درخواست — فارسی پیش‌فرض؛ `Accept-Language: en` انگلیسی
    // -----------------------------------------------------------------------
    builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

    builder.Services.Configure<RequestLocalizationOptions>(options =>
    {
        var supportedCultures = new[] { "fa", "fa-IR", "en", "en-US" }
            .Select(culture => new CultureInfo(culture))
            .ToArray();

        options.DefaultRequestCulture = new RequestCulture("fa");
        options.SupportedCultures = supportedCultures;
        options.SupportedUICultures = supportedCultures;
    });

    // -----------------------------------------------------------------------
    // 4) Controllerها + قرارداد JSON
    // -----------------------------------------------------------------------
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            // جلوگیری از حلقه در گراف روابط EF (اگر موجودیت مستقیم برگردد)
            options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;

            // enumها روی سیم رشتهٔ camelCase می‌شوند، نه عدد.
            // ⚠️ عدد در JSON یعنی افزودن یک عضو enum در آینده می‌تواند معنای
            // داده‌های قدیمی را عوض کند.
            options.JsonSerializerOptions.Converters.Add(
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));

            /* تاریخ‌ها در مرز JSON: پیش‌فرض شمسی؛ با DateDisplay:Calendar=Gregorian خاموش می‌شود. */
            var useJalali = !string.Equals(
                builder.Configuration["DateDisplay:Calendar"], "Gregorian",
                StringComparison.OrdinalIgnoreCase);
            options.JsonSerializerOptions.Converters.Add(
                new JalaliDateTimeConverter(useJalali));
            options.JsonSerializerOptions.Converters.Add(
                new NullableJalaliDateTimeConverter(useJalali));

            options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        })
        .ConfigureApiBehaviorOptions(options =>
        {
            // خطای اعتبارسنجی مدل (DataAnnotations) هم با همان قرارداد ApiResponse
            options.InvalidModelStateResponseFactory = context =>
            {
                var localizer = context.HttpContext.RequestServices
                    .GetRequiredService<IStringLocalizer<SharedResource>>();

                var errors = context.ModelState.Values
                    .SelectMany(entry => entry.Errors)
                    .Select(error => error.ErrorMessage)
                    .Where(message => !string.IsNullOrWhiteSpace(message))
                    .Distinct()
                    .ToList();

                var response = ApiResponseHelper.Error(localizer["api.invalidModel"].Value, errors);
                response.CorrelationId = CorrelationIdMiddleware.GetCorrelationId(context.HttpContext);

                return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(response);
            };
        });

    // -----------------------------------------------------------------------
    // 5) FluentValidation — اسکن خودکار Validatorها
    // -----------------------------------------------------------------------
    builder.Services.AddFluentValidationAutoValidation();
    builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

    // -----------------------------------------------------------------------
    // 6) احراز هویت JWT
    // -----------------------------------------------------------------------
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;   // نام Claimها حفظ شود (sub/role/perm)

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!)),
                ClockSkew = TimeSpan.Zero,      // انقضای دقیق، بدون تخفیف ۵ دقیقه‌ای پیش‌فرض
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 }, // پین الگوریتم
                NameClaimType = AuthClaims.FullName,
                RoleClaimType = AuthClaims.Role,
            };

            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    /* ابطال فوری نشست (ADR-032): stampِ داخل توکن باید با stamp
                       فعلی کاربر برابر باشد؛ اگر admin نشست را باطل یا نقش را عوض
                       کرده، توکنِ هنوز-معتبر بی‌درنگ ۴۰۱ می‌گیرد.
                       فقط وقتی بررسی می‌شود که توکن claim «sst» داشته باشد؛ سرور
                       همیشه آن را می‌گذارد، پس توکن معتبرِ بدون sst عملاً ممکن نیست
                       (این شرط سازگاری با توکن‌های تستی است). */
                    var stamp = context.Principal?.FindFirst(AuthClaims.SecurityStamp)?.Value;
                    if (string.IsNullOrEmpty(stamp))
                        return;

                    var userIdClaim = context.Principal?.FindFirst(AuthClaims.UserId)?.Value;
                    if (!Guid.TryParse(userIdClaim, out var userId))
                        return;

                    var validator = context.HttpContext.RequestServices
                        .GetRequiredService<ISecurityStampValidator>();

                    if (!await validator.IsValidAsync(userId, stamp, context.HttpContext.RequestAborted))
                        context.Fail("Security stamp mismatch");
                },
                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/json; charset=utf-8";

                    var localizer = context.HttpContext.RequestServices
                        .GetRequiredService<IStringLocalizer<SharedResource>>();

                    var response = ApiResponseHelper.Unauthorized(localizer["api.unauthorized"].Value);
                    response.CorrelationId = CorrelationIdMiddleware.GetCorrelationId(context.HttpContext);

                    await context.Response.WriteAsJsonAsync(response);
                },
                OnForbidden = async context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json; charset=utf-8";

                    var localizer = context.HttpContext.RequestServices
                        .GetRequiredService<IStringLocalizer<SharedResource>>();

                    var response = ApiResponseHelper.Forbidden(localizer["api.forbidden"].Value);
                    response.CorrelationId = CorrelationIdMiddleware.GetCorrelationId(context.HttpContext);

                    await context.Response.WriteAsJsonAsync(response);
                },
            };
        });

    // -----------------------------------------------------------------------
    // 7) مجوزدهی — یک Policy برای هر کلید مجوز (نه Policy نقش‌محور)
    // -----------------------------------------------------------------------
    builder.Services.AddAuthorization(options => options.AddPermissionPolicies());
    builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler,
        PermissionAuthorizationHandler>();

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentUser, HttpUserContext>();

    // -----------------------------------------------------------------------
    // 8) Rate Limiting — سقف درخواست بر اساس IP
    // -----------------------------------------------------------------------
    var generalLimit = ReadLimit(builder.Configuration, "RateLimiting:General", 100, 1);
    var authLimit = ReadLimit(builder.Configuration, "RateLimiting:AuthEndpoints", 5, 1);
    var writeLimit = ReadLimit(builder.Configuration, "RateLimiting:WriteEndpoints", 30, 1);
    var uploadLimit = ReadLimit(builder.Configuration, "RateLimiting:UploadEndpoints", 10, 1);

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.OnRejected = async (context, cancellationToken) =>
        {
            context.HttpContext.Response.ContentType = "application/json; charset=utf-8";

            var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var value)
                ? value.TotalSeconds
                : (double?)null;

            if (retryAfter.HasValue)
                context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.Value).ToString();

            var response = ApiResponseHelper.Error(
                context.HttpContext.RequestServices
                    .GetRequiredService<IStringLocalizer<SharedResource>>()["api.rateLimited"].Value);
            response.CorrelationId = CorrelationIdMiddleware.GetCorrelationId(context.HttpContext);

            await context.HttpContext.Response.WriteAsJsonAsync(response, cancellationToken);
        };

        // سیاست پیش‌فرض: هر IP، پنجرهٔ ثابت. Health از محدودیت مستثنی است.
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            if (context.Request.Path.StartsWithSegments("/health"))
                return RateLimitPartition.GetNoLimiter("health");

            return RateLimitPartition.GetFixedWindowLimiter(ResolveClientIp(context), _ =>
                new FixedWindowRateLimiterOptions
                {
                    PermitLimit = generalLimit.PermitLimit,
                    Window = generalLimit.Window,
                    QueueLimit = 0,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                });
        });

        AddFixedPolicy(options, "auth-strict", authLimit);
        AddFixedPolicy(options, "write-strict", writeLimit);
        AddFixedPolicy(options, "upload-strict", uploadLimit);
    });

    // -----------------------------------------------------------------------
    // 9) CORS — فقط دامنه‌های مجاز؛ هرگز * همراه با Credentials
    // -----------------------------------------------------------------------
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                         ?? Array.Empty<string>();

    builder.Services.AddCors(options => options.AddPolicy("DefaultCors", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
        }
        else
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
        }
    }));

    // -----------------------------------------------------------------------
    // 10) Swagger — فقط توسعه (در تولید نقشهٔ API را لو می‌دهد)
    // -----------------------------------------------------------------------
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "Clinic API",
            Version = "v1",
            Description = "قالب زیرساختی — Clean Architecture، JWT، Rate Limiting",
        });

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "توکن JWT را وارد کنید (بدون پیشوند Bearer).",
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer",
                    },
                },
                Array.Empty<string>()
            },
        });
    });

    // -----------------------------------------------------------------------
    // 11) Forwarded Headers — IP واقعی پشت Nginx
    // -----------------------------------------------------------------------
    var trustedProxies = builder.Configuration
        .GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? Array.Empty<string>();
    var trustedNetworks = builder.Configuration
        .GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? Array.Empty<string>();

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        /* ⚠️ فقط یک hop (Nginx)؛ بدون این سقف، زنجیرهٔ طولانی X-Forwarded-For
           می‌تواند IP انتخابی مهاجم را به پارتیشن Rate Limit برساند. */
        options.ForwardLimit = 1;

        foreach (var proxy in trustedProxies)
        {
            if (System.Net.IPAddress.TryParse(proxy, out var address))
                options.KnownProxies.Add(address);
        }

        foreach (var network in trustedNetworks)
        {
            if (TryParseNetwork(network, out var parsed))
                options.KnownNetworks.Add(parsed);
        }
    });

    if (trustedProxies.Length == 0 && trustedNetworks.Length == 0)
    {
        /* ⚠️ خالی بودن این فهرست «خطا» نیست: اگر Kestrel مستقیم در لبه باشد
           درست است. ولی پشت Nginx/ARR یعنی RemoteIpAddress همه‌جا IP پراکسی،
           پس پارتیشن Rate Limit برای همهٔ کاربران یکی می‌شود و auth-strict
           (۵/دقیقه) سراسری عمل می‌کند. در Production این را Error می‌نویسیم تا
           در لاگ گم نشود؛ راه‌حل در docs/DEPLOYMENT.md (§ داکر و § IIS). */
        var message =
            "ForwardedHeaders:KnownProxies/KnownNetworks خالی است؛ اگر این سرویس پشت " +
            "پراکسی/ترمینیتور اجرا می‌شود، همهٔ کاربران یک IP دیده می‌شوند و Rate Limit " +
            "سراسری می‌شود. مقداردهی: ForwardedHeaders__KnownNetworks__0=<CIDR پراکسی> " +
            "یا ForwardedHeaders__KnownProxies__0=<IP پراکسی>.";

        if (builder.Environment.IsProduction())
            Log.Error(message);
        else
            Log.Warning(message);
    }

    var app = builder.Build();

    /* ⚠️ ApiResponseHelper در لایهٔ Application است و به IStringLocalizer
       دسترسی ندارد؛ پیام‌های پیش‌فرض آن با همین قلاب و بر اساس زبان جاری
       هر درخواست ترجمه می‌شوند. */
    var sharedLocalizer = app.Services.GetRequiredService<IStringLocalizer<SharedResource>>();
    ApiResponseHelper.UseLocalizer(key => sharedLocalizer[key].Value);

    // -----------------------------------------------------------------------
    // 12) Pipeline — ترتیب این خطوط بخشی از مدل امنیتی است
    // -----------------------------------------------------------------------
    app.UseForwardedHeaders();

    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate =
            "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("CorrelationId", CorrelationIdMiddleware.GetCorrelationId(httpContext));
            diagnosticContext.Set("ClientIp", ResolveClientIp(httpContext));
        };
    });

    // 1. شناسهٔ ردیابی — اولین Middleware تا در همهٔ لاگ‌ها باشد
    app.UseMiddleware<CorrelationIdMiddleware>();

    // 2. زبان درخواست — پیش از هر Middlewareی که پیام کاربر تولید می‌کند
    app.UseRequestLocalization();

    // 3. هدرهای امنیتی
    app.UseMiddleware<SecurityHeadersMiddleware>();

    // 4. مدیریت متمرکز خطا — همهٔ استثناهای پایین‌دستی را می‌گیرد
    app.UseMiddleware<GlobalExceptionMiddleware>();

    if (builder.Configuration.GetValue("Https:Redirect", !app.Environment.IsDevelopment()))
        app.UseHttpsRedirection();

    // 5. Rate Limiting
    app.UseRateLimiter();

    // 6. CORS — پیش از Authentication
    app.UseCors("DefaultCors");

    // 7. احراز هویت و مجوزدهی
    app.UseAuthentication();
    app.UseAuthorization();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Clinic API v1");
            options.DocumentTitle = "Clinic API — Swagger";
        });
    }

    app.MapControllers();
    app.MapHub<Clinic.API.Hubs.QueueHub>(Clinic.API.Hubs.QueueHub.Route);

    // -----------------------------------------------------------------------
    // 13) سلامت سرویس — Liveness و Readiness جدا
    // -----------------------------------------------------------------------
    app.MapGet("/health/live", () => Results.Ok(new
    {
        status = "alive",
        service = "Clinic.API",
        timestamp = DateTime.UtcNow,
    })).AllowAnonymous();

    app.MapGet("/health", async (AppDbContext db, CancellationToken cancellationToken) =>
    {
        var databaseReachable = await db.Database.CanConnectAsync(cancellationToken);

        var payload = new
        {
            status = databaseReachable ? "healthy" : "degraded",
            service = "Clinic.API",
            database = databaseReachable ? "up" : "down",
            timestamp = DateTime.UtcNow,
        };

        return databaseReachable
            ? Results.Ok(payload)
            : Results.Json(payload, statusCode: StatusCodes.Status503ServiceUnavailable);
    }).AllowAnonymous();

    // -----------------------------------------------------------------------
    // 14) مهاجرت و دادهٔ اولیه (فقط با تنظیمات صریح)
    // -----------------------------------------------------------------------
    if (app.Configuration.GetValue("Database:MigrateOnStartup", false)
        || app.Configuration.GetValue("Database:SeedOnStartup", false))
    {
        using var scope = app.Services.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DbInitializer>();

        try
        {
            if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
                await initializer.MigrateAsync();

            if (app.Configuration.GetValue("Database:SeedOnStartup", false))
            {
                await initializer.SeedAsync(
                    app.Configuration["Seed:AdminEmail"] ?? "admin@example.com",
                    app.Configuration["Seed:AdminPassword"] ?? "Admin@12345",
                    app.Configuration["Seed:AdminFullName"] ?? "مدیر سامانه");
            }
        }
        catch (Exception exception)
        {
            Log.Fatal(exception,
                "مهاجرت/Seed در زمان راه‌اندازی شکست خورد. اتصال دیتابیس و migrationها را بررسی کنید.");

            /* در توسعه، شکست پرصدا بهتر از اجرای نیمه‌کاره است. در تولید،
               سرویس بالا می‌ماند تا /health وضعیت را گزارش کند و orchestrator
               بتواند تلاش مجدد کند. */
            if (app.Environment.IsDevelopment()) throw;
        }
    }

    await app.RunAsync();
}
catch (Exception exception)
{
    /* ⚠️ ابزار `dotnet ef` عمداً Host را با HostAbortedException قطع می‌کند تا
       فقط سرویس‌های طراحی ساخته شوند. این خطا نیست، ولی اگر Fatal لاگ شود
       توسعه‌دهنده فکر می‌کند migration شکست خورده است. */
    if (!EF.IsDesignTime)
        Log.Fatal(exception, "برنامه به‌دلیل خطای راه‌اندازی متوقف شد.");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

// ===========================================================================
// توابع کمکی محلی
// ===========================================================================

/// <summary>خواندن یک سیاست Rate Limit از پیکربندی (مقدار پیش‌فرض = مقدار مستندشده).</summary>
static (int PermitLimit, TimeSpan Window) ReadLimit(IConfiguration configuration, string section,
    int defaultPermitLimit, int defaultWindowMinutes)
{
    var permitLimit = configuration.GetValue($"{section}:PermitLimit", defaultPermitLimit);
    var windowMinutes = configuration.GetValue($"{section}:WindowMinutes", defaultWindowMinutes);

    return (permitLimit > 0 ? permitLimit : defaultPermitLimit,
        TimeSpan.FromMinutes(windowMinutes > 0 ? windowMinutes : defaultWindowMinutes));
}

/// <summary>ثبت یک سیاست پنجرهٔ ثابت به ازای هر IP.</summary>
static void AddFixedPolicy(RateLimiterOptions options, string policyName,
    (int PermitLimit, TimeSpan Window) limit)
{
    options.AddPolicy(policyName, context =>
        RateLimitPartition.GetFixedWindowLimiter(ResolveClientIp(context), _ =>
            new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit.PermitLimit,
                Window = limit.Window,
                QueueLimit = 0,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            }));
}

/// <summary>
/// IP کلاینت برای Partition. پس از <c>UseForwardedHeaders</c>، مقدار
/// <c>RemoteIpAddress</c> قابل اعتماد است؛ هدر خام خوانده نمی‌شود.
/// </summary>
static string ResolveClientIp(HttpContext context) =>
    context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

/// <summary>تبدیل CIDR (مثل <c>172.28.0.0/24</c>) به شبکهٔ مورد اعتماد پروکسی.</summary>
static bool TryParseNetwork(string value, out Microsoft.AspNetCore.HttpOverrides.IPNetwork network)
{
    network = null!;

    var span = value.AsSpan().Trim();
    var slash = span.IndexOf('/');
    if (slash <= 0 || slash == span.Length - 1)
        return false;

    if (!System.Net.IPAddress.TryParse(span[..slash], out var address)
        || !int.TryParse(span[(slash + 1)..], out var prefixLength))
        return false;

    var maxPrefix = address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128;
    if (prefixLength < 0 || prefixLength > maxPrefix)
        return false;

    network = new Microsoft.AspNetCore.HttpOverrides.IPNetwork(address, prefixLength);
    return true;
}

/// <summary>برای تست‌های یکپارچگی (WebApplicationFactory) لازم است.</summary>
public partial class Program;
