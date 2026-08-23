using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Outbreak.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Firebase Admin SDK ─────────────────────────────────────────────────────
var googleCredential = GoogleCredential.FromFile("firebase-service-account.json");

FirebaseApp.Create(new AppOptions
{
    Credential = googleCredential
});

// ── Firestore (explicit credential — không dùng Application Default Credentials) ──
builder.Services.AddSingleton(_ =>
    new FirestoreDbBuilder
    {
        ProjectId  = "outbreak-e4215",
        Credential = googleCredential
    }.Build()
);

// ── Application Services ───────────────────────────────────────────────────
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// ── ASP.NET Core ───────────────────────────────────────────────────────────
builder.Services.AddHttpClient();
builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title       = "OUTBREAK API",
        Version     = "v1",
        Description = "Backend REST API for OUTBREAK – Asymmetric Multiplayer Game (SU26SE490)"
    });
});

var app = builder.Build();

// ── Middleware Pipeline ────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "OUTBREAK API v1");
        c.RoutePrefix = string.Empty; // Swagger at root: https://localhost:{port}/
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();