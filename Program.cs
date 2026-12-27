
using System.Text;
using FluentValidation;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Middleware;
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Services;
using IoTTelemetryLab.Settings;
using IoTTelemetryLab.Validation;
using IoTTelemetryLab.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ===== 1. Реєстрація служб =====

// 1.1 База даних
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Не знайдено ConnectionStrings:Default в appsettings.json");

var csb = new SqliteConnectionStringBuilder(connectionString);

if (!string.Equals(csb.DataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
{
    var projectRoot = Path.GetFullPath(
        Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            ".."));

    var databasePath = Path.Combine(
        projectRoot,
        "iot_telemetry.db");

    csb.DataSource = databasePath;

}

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseSqlite(csb.ConnectionString)
    .LogTo(
        SqlCommandCounter.OnLog,
        new[] { DbLoggerCategory.Database.Command.Name },
        LogLevel.Information));

// 1.2 Репозиторії та налаштування
builder.Services.AddScoped<ITelemetryRepository, TelemetryRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

builder.Services.Configure<TelemetrySettings>(
    builder.Configuration.GetSection("Telemetry"));

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));

// 1.3 Контролери, валідація, єдиний формат помилок
builder.Services.AddControllers();

builder.Services.AddValidatorsFromAssemblyContaining<CreateReadingRequestValidator>();

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["traceId"] =
            context.HttpContext.TraceIdentifier);

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// 1.4 Безпека
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtSettings>()
    ?? throw new InvalidOperationException(
        "Не знайдено секцію Jwt в appsettings.json");

if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key має містити щонайменше 32 байти (256 біт) для HS256.");
}

builder.Services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddSingleton<ITokenService, TokenService>();

// JWT Authentication
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,

            ValidateAudience = true,
            ValidAudience = jwt.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt.Key)),

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),

            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

// Авторизаційна політика для створення показників
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.CanWriteReadings, policy =>
        policy.RequireAssertion(context =>
            context.User.IsInRole(Roles.Admin) ||
            context.User.HasClaim(claim => claim.Type == "circuit")));
});

// ===== 2. Створення застосунку =====
var app = builder.Build();

// ===== 3. Підготовка бази даних =====
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var db = services.GetRequiredService<AppDbContext>();

    // Застосування всіх наявних міграцій.
    await db.Database.MigrateAsync();

    // Початкове наповнення та створення користувачів.
    await DbInitializer.InitializeAsync(services);
}

// ===== 4. Конвеєр Middleware =====
app.UseMiddleware<RequestTimingMiddleware>();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ===== 5. Запуск =====
app.Run();
