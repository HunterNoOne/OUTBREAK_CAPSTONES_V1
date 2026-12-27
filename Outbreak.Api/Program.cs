using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Outbreak.Api.Middleware;
using Outbreak.Api.Services;
using Outbreak.Api.Services.Session;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;

var envFilePath = new[]
{
    Path.Combine(Directory.GetCurrentDirectory(), ".env"),
    Path.Combine(Directory.GetCurrentDirectory(), "Outbreak.Api", ".env"),
    Path.Combine(AppContext.BaseDirectory, ".env")
}.FirstOrDefault(File.Exists);

if (!string.IsNullOrEmpty(envFilePath))
{
    foreach (var line in File.ReadAllLines(envFilePath))
    {
        var trimmed = line.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith("#")) continue;
        var separatorIdx = trimmed.IndexOf('=');
        if (separatorIdx > 0)
        {
            var key = trimmed[..separatorIdx].Trim();
            var val = trimmed[(separatorIdx + 1)..].Trim();
            if ((val.StartsWith('"') && val.EndsWith('"')) || (val.StartsWith('\'') && val.EndsWith('\'')))
            {
                val = val[1..^1];
            }
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, val);
            }
        }
    }
}

var builder = WebApplication.CreateBuilder(args);

JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

var firebaseJson = Environment.GetEnvironmentVariable("FIREBASE_SERVICE_ACCOUNT");

if (string.IsNullOrWhiteSpace(firebaseJson))
{
    var searchPaths = new[]
    {
        Path.Combine(AppContext.BaseDirectory, "firebase-service-account.json"),
        Path.Combine(Directory.GetCurrentDirectory(), "firebase-service-account.json"),
        "firebase-service-account.json",
        "/app/firebase-service-account.json"
    };

    foreach (var path in searchPaths)
    {
        if (File.Exists(path))
        {
            firebaseJson = File.ReadAllText(path);
            break;
        }
    }
}

if (string.IsNullOrWhiteSpace(firebaseJson))
{
    throw new InvalidOperationException(
        "FIREBASE_SERVICE_ACCOUNT is not configured and firebase-service-account.json was not found."
    );
}

#pragma warning disable CS0618
var googleCredential = GoogleCredential.FromJson(firebaseJson);
#pragma warning restore CS0618
FirebaseApp.Create(new AppOptions
{
    Credential = googleCredential
});

builder.Services.AddSingleton(_ =>
    new FirestoreDbBuilder
    {
        ProjectId = "outbreak-e4215",
        Credential = googleCredential
    }.Build()
);

builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IOtpStore, MemoryOtpStore>();
builder.Services.AddSingleton<ISessionCache, MemorySessionCache>();
builder.Services.AddSingleton<ISessionConnectionManager, InMemorySessionConnectionManager>();

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IRequestAuthenticator, FirebaseRequestAuthenticator>();
builder.Services.AddScoped<IMatchHistoryService, MatchHistoryService>();
builder.Services.AddScoped<IShopService, ShopService>();

builder.Services.AddHttpClient<IAiQuizService, GeminiAiQuizService>();
builder.Services.AddHttpClient<IPayOsService, PayOsService>();
builder.Services.AddScoped<EducationalService>();

builder.Services.AddHttpClient();

builder.Services.AddHttpClient<ICloudinaryStorageService, CloudinaryStorageService>();
builder.Services.AddControllers();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.Authority = "https://securetoken.google.com/outbreak-e4215";
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "https://securetoken.google.com/outbreak-e4215",
            ValidateAudience = true,
            ValidAudience = "outbreak-e4215",
            ValidateLifetime = true,
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization();

static string ResolveClientRateLimitKey(HttpContext httpContext)
{
    if (httpContext.Request.Headers.TryGetValue("CF-Connecting-IP", out var cfIp) &&
        !string.IsNullOrWhiteSpace(cfIp))
    {
        return cfIp.ToString().Trim();
    }

    if (httpContext.Request.Headers.TryGetValue("X-Forwarded-For", out var xff) &&
        !string.IsNullOrWhiteSpace(xff))
    {
        var firstIp = xff.ToString().Split(',')[0].Trim();
        if (!string.IsNullOrEmpty(firstIp))
            return firstIp;
    }

    return httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "15";
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Quá nhiều yêu cầu. Vui lòng thử lại sau ít giây." },
            cancellationToken);
    };

    options.AddPolicy("auth-otp", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ResolveClientRateLimitKey(httpContext),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("auth-general", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ResolveClientRateLimitKey(httpContext),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "OUTBREAK API",
        Version = "v1",
        Description =
            "Backend REST API for OUTBREAK – Asymmetric Multiplayer Game"
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAdminWeb", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseForwardedHeaders();

app.UseCors("AllowAdminWeb");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "OUTBREAK API v1");
        c.RoutePrefix = "";
    });
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exceptionFeature = context.Features.Get<IExceptionHandlerPathFeature>();
        if (exceptionFeature?.Error != null)
        {
            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GlobalExceptionHandler");
            logger.LogError(exceptionFeature.Error, "Unhandled exception on {Path}", exceptionFeature.Path);
        }

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau." });
    });
});

app.UseHttpsRedirection();

app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(30)
});
app.UseMiddleware<SessionWebSocketMiddleware>();

app.UseRateLimiter();

var uploadsRoot = Path.Combine(app.Environment.ContentRootPath, "wwwroot", "uploads");
Directory.CreateDirectory(Path.Combine(uploadsRoot, "characters"));
app.UseStaticFiles();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsRoot),
    RequestPath = "/uploads"
});
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    service = "outbreak-api",
    utc = DateTime.UtcNow
})).DisableRateLimiting();

app.MapMethods("/api/health", new[] { "HEAD" }, () => Results.Ok()).DisableRateLimiting();

app.MapControllers();

app.Run();