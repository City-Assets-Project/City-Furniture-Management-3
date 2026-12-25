
using System.Reflection;
using QuestPDF.Infrastructure;
using System.Text;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using CityAssets.Core.Interfaces;
using CityAssets.Infrastructure.Data;
using CityAssets.Api.Options;
using CityAssets.Infrastructure.Data.Seed;
using CityAssets.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;

// ---------- Database ----------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is missing. Set it using User Secrets.");

builder.Services.AddDbContext<AppDbContext>(
    options => options.UseNpgsql(connectionString));

// ---------- JWT authentication ----------
var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
var jwt = jwtSection.Get<JwtOptions>() ?? new JwtOptions();

if (jwt.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters.");
}

builder.Services.Configure<JwtOptions>(jwtSection);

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
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = AppClaims.Name,
            RoleClaimType = AppClaims.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var db = context.HttpContext.RequestServices
                    .GetRequiredService<AppDbContext>();

                var principal = context.Principal!;

                if (!int.TryParse(
                    principal.FindFirst(AppClaims.UserId)?.Value,
                    out var userId))
                {
                    context.Fail("The token has no user id.");
                    return;
                }

                var current = await db.Users
                    .Where(u => u.Id == userId)
                    .Select(u => new
                    {
                        u.IsActive,
                        Role = u.Role.Name
                    })
                    .FirstOrDefaultAsync(
                        context.HttpContext.RequestAborted);

                if (current is null ||
                    !current.IsActive ||
                    current.Role != principal.FindFirst(AppClaims.Role)?.Value)
                {
                    context.Fail(
                        "The account was deactivated or its role changed. Log in again.");
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy =
        new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();
});

// ---------- Application services ----------

// Email settings
builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection("Smtp"));

builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();

builder.Services.AddScoped<
    IMaintenanceNotificationObserver,
    EmailNotificationObserver>();

// Existing services
builder.Services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IProfileService, ProfileService>();

builder.Services.AddScoped<MaintenanceReportService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<INotificationService, NotificationService>();

builder.Services.AddScoped<IAssetTypeService, AssetTypeService>();
builder.Services.AddScoped<IAssetService, AssetService>();
builder.Services.AddScoped<IDistrictService, DistrictService>();
builder.Services.AddScoped<ISpecialtyService, SpecialtyService>();

// Person 3: inspection and work-order workflow
builder.Services.AddScoped<MaintenancePhotoStore>();
builder.Services.AddScoped<MaintenanceNotificationEvents>();
builder.Services.AddScoped<IInspectionService, InspectionService>();
builder.Services.AddScoped<IWorkOrderService, WorkOrderService>();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();

// ---------- Swagger ----------
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CityAssets API",
        Version = "v1"
    });

    var bearer = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Log in with POST /api/auth/login, then paste only the token here (no 'Bearer ' prefix).",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Type = ReferenceType.SecurityScheme,
            Id = "Bearer"
        }
    };

    options.AddSecurityDefinition("Bearer", bearer);

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            [bearer] = Array.Empty<string>()
        });

    var xmlFile = Path.Combine(
        AppContext.BaseDirectory,
        $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");

    if (File.Exists(xmlFile))
    {
        options.IncludeXmlComments(xmlFile);
    }
});

// ---------- Build application ----------
var app = builder.Build();

// ---------- Database migration and seeding ----------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db, logger);
}

// ---------- Swagger UI ----------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
        options.EnablePersistAuthorization());
}

// ---------- Middleware ----------
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
