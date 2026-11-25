using System.Text;
using Dialogix.Api.Hubs;
using Dialogix.Domain.Abstractions;
using Dialogix.Domain.Entities;
using Dialogix.Infrastructure.Ai;
using Dialogix.Infrastructure.Auth;
using Dialogix.Infrastructure.Ml;
using Dialogix.Infrastructure.Persistence;
using Dialogix.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.ML;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// The React dev server (Vite) runs on a different origin (localhost:5173) than the API
// (localhost:5123) — browsers block cross-origin requests by default unless the server
// explicitly opts in. AllowCredentials is needed because the SignalR JS client's negotiate
// request uses credentialed XHR under some transports; that requires naming exact origins
// via WithOrigins() instead of the simpler AllowAnyOrigin() (the two are mutually exclusive).
// Both origins are allowed since both setups remain valid: localhost:5173 for `npm run dev`,
// localhost:8080 for the fully-containerized frontend (nginx) added in Phase 7.
const string FrontendCorsPolicy = "FrontendDev";
builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:8080")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// "DefaultConnection" is read from configuration — in dev that comes from User Secrets
// (dotnet user-secrets), never from appsettings.json, so the password never touches git.
builder.Services.AddDbContext<DialogixDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IMessageService, MessageService>();

// The toxicity classifier model is copied alongside this build's output (see the <None>
// content item in Dialogix.Infrastructure.csproj), so it's always found relative to where
// the app actually runs from, regardless of working directory.
var toxicityModelPath = Path.Combine(AppContext.BaseDirectory, "MlModels", "toxicity-model.zip");
builder.Services.AddPredictionEnginePool<ToxicityModelInput, ToxicityModelOutput>()
    .FromFile(modelName: ToxicityClassifierService.ModelName, filePath: toxicityModelPath, watchForChanges: true);
builder.Services.AddScoped<IToxicityClassifier, ToxicityClassifierService>();

// Binds the "Ollama" section (BaseUrl/Model) from appsettings.json — not a secret, since
// Ollama runs locally with no authentication. A typed HttpClient (via AddHttpClient<TClient,
// TImplementation>) is the recommended pattern over `new HttpClient()` — it's pooled/reused
// by IHttpClientFactory instead of risking socket exhaustion. The timeout is generous because
// local CPU-only LLM inference is noticeably slower than a typical API call (tens of seconds).
builder.Services.Configure<OllamaOptions>(builder.Configuration.GetSection(OllamaOptions.SectionName));
builder.Services.AddHttpClient<IAiAssistantService, OllamaAiAssistantService>((sp, client) =>
{
    var ollamaOptions = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
    client.BaseAddress = new Uri(ollamaOptions.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(180);
});

// Binds the "Jwt" section (Key/Issuer/Audience/AccessTokenMinutes) from configuration.
// Like the DB connection string, Jwt:Key is a secret and must come from User Secrets, not appsettings.json.
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

// AddStackExchangeRedis makes SignalR publish every message through Redis pub/sub instead of
// just an in-process list of connections. Without this, once we run multiple API replicas in
// Kubernetes, a message sent by a client connected to Pod A would never reach a client
// connected to Pod B — each pod's in-memory SignalR state is otherwise completely isolated.
builder.Services.AddSignalR()
    .AddStackExchangeRedis(builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379");

var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Without this, ASP.NET Core silently remaps short claim names like "sub" to long
        // legacy XML-schema URIs (a historical WS-Federation compatibility behavior), which
        // makes reading claims back out confusing. Keep claim names exactly as issued.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["Key"] ?? string.Empty))
        };
        options.Events = new JwtBearerEvents
        {
            // Browser/JS SignalR clients can't attach an Authorization header to the
            // WebSocket handshake itself, so the client instead sends the token as a query
            // string parameter (?access_token=...). This reads it from there — but ONLY for
            // requests under /hubs, so normal REST API calls still require a real header.
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Applying migrations automatically at startup means `docker compose up` works immediately
// against a brand-new, empty database without a separate manual `dotnet ef database update`
// step — convenient for a single-instance local setup like this one. Note this specific
// pattern doesn't scale cleanly to multiple replicas in production (every replica would race
// to apply the same migration simultaneously on startup) — that's a problem for a later
// phase (Kubernetes); for now, with one container, it's simply convenient and safe.
using (var migrationScope = app.Services.CreateScope())
{
    var migrationDb = migrationScope.ServiceProvider.GetRequiredService<DialogixDbContext>();
    await migrationDb.Database.MigrateAsync();
}

// Seed the AI assistant pseudo-user once at startup, if it doesn't already exist. It has a
// fixed, well-known Id (Domain.Abstractions.AiAssistant.UserId) so every environment ends up
// with the exact same assistant identity, and conversations can reference it like any member.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DialogixDbContext>();
    var assistantExists = await db.Users.AnyAsync(u => u.Id == AiAssistant.UserId);
    if (!assistantExists)
    {
        db.Users.Add(new User
        {
            Id = AiAssistant.UserId,
            Email = AiAssistant.Email,
            DisplayName = AiAssistant.DisplayName,
            IsAiAssistant = true,
            // The assistant never logs in via the normal auth flow, so there's no real
            // password to hash — an empty hash can never match any user-supplied password.
            PasswordHash = string.Empty
        });
        await db.SaveChangesAsync();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors(FrontendCorsPolicy);

// Authentication must run before Authorization: it figures out *who* the caller is
// (validates the JWT, populates HttpContext.User); Authorization then decides *what*
// that identity is allowed to do.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");

app.Run();
