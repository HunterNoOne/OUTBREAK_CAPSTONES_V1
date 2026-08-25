using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Outbreak.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// =====================================================
// Firebase Service Account
// =====================================================

var firebaseJson = Environment.GetEnvironmentVariable(
    "FIREBASE_SERVICE_ACCOUNT"
);

if (string.IsNullOrWhiteSpace(firebaseJson))
{
    throw new InvalidOperationException(
        "FIREBASE_SERVICE_ACCOUNT is not configured."
    );
}

var googleCredential =
    GoogleCredential.FromJson(firebaseJson);

// =====================================================
// Firebase Admin SDK
// =====================================================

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
// Build
// =====================================================

var app = builder.Build();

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