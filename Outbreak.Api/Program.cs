using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Outbreak.Api.Services;

var builder = WebApplication.CreateBuilder(args);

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

var googleCredential = GoogleCredential.FromJson(firebaseJson);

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

// Educational / Quiz Services
builder.Services.AddHttpClient<IAiQuizService, GeminiAiQuizService>();
builder.Services.AddScoped<EducationalService>();

// =====================================================
// ASP.NET Core
// =====================================================

builder.Services.AddHttpClient();

builder.Services.AddControllers();

builder.Services.AddAuthorization();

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

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();