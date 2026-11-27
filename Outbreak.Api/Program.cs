using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Outbreak.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;

var envFilePath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envFilePath))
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

// =====================================================
// Firebase Service Account
// =====================================================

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

// =====================================================
// Firebase Admin SDK
// =====================================================

#pragma warning disable CS0618 // Kệ cái warning obsolete của Google
var googleCredential = GoogleCredential.FromJson(firebaseJson);
#pragma warning restore CS0618
FirebaseApp.Create(new AppOptions
{
    Credential = googleCredential
});

// =====================================================
// Firestore
// =====================================================

builder.Services.AddSingleton(_ =>
    new FirestoreDbBuilder
    {
        ProjectId = "outbreak-e4215",
        Credential = googleCredential
    }.Build()
);

// =====================================================
// Application Services
// =====================================================

builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IRequestAuthenticator, FirebaseRequestAuthenticator>();
builder.Services.AddScoped<IMatchHistoryService, MatchHistoryService>();

// Educational / Quiz Services
builder.Services.AddHttpClient<IAiQuizService, GeminiAiQuizService>();
builder.Services.AddScoped<EducationalService>();

// =====================================================
// ASP.NET Core
// =====================================================

builder.Services.AddHttpClient();

builder.Services.AddControllers();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // QUAN TRỌNG: Tắt tự động đổi tên Claim trong .NET 8+
        options.Authority = "https://securetoken.google.com/outbreak-e4215";
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "https://securetoken.google.com/outbreak-e4215",
            ValidateAudience = true,
            ValidAudience = "outbreak-e4215",
            ValidateLifetime = true,
            RoleClaimType = "role" // Phân quyền role dựa trên Firebase Custom Claim
        };
    });

builder.Services.AddAuthorization();

// =====================================================
// Rate Limiting (IP-partitioned fixed window on Auth/OTP)
// =====================================================

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Quá nhiều yêu cầu. Vui lòng thử lại sau." },
            cancellationToken);
    };

    options.AddPolicy("auth-otp", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("auth-general", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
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

// =====================================================
// CORS (Cho phép Web Dashboard gọi API)
// =====================================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAdminWeb", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// =====================================================
// Build
// =====================================================

var app = builder.Build();

app.UseCors("AllowAdminWeb");

// =====================================================
// Swagger
// =====================================================

app.UseSwagger();

app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint(
        "/swagger/v1/swagger.json",
        "OUTBREAK API v1"
    );

    c.RoutePrefix = "";
});

// =====================================================
// Middleware
// =====================================================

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

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();