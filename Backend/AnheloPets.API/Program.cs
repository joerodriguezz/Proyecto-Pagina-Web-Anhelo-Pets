using Microsoft.EntityFrameworkCore;
using AnheloPets.API.Data;
using AnheloPets.API.Services;
using AnheloPets.API.Repository;
using AnheloPets.API.Middleware;
using Npgsql;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Controllers
builder.Services.AddControllers(options => options.Filters.Add<AnheloPets.API.Filters.AuditActorFilter>());
builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<AnimalRepository>();
builder.Services.AddScoped<RescueRepository>();
builder.Services.AddScoped<FosterHomeRepository>();
builder.Services.AddScoped<AnimalMedicalRecordRepository>();
builder.Services.AddScoped<VeterinarianRepository>();
builder.Services.AddScoped<RoleRepository>();
builder.Services.AddScoped<UserAdminRepository>();
builder.Services.AddScoped<VolunteerRepository>();
builder.Services.AddScoped<DonationRepository>();
builder.Services.AddScoped<AdoptionRequestRepository>();
builder.Services.AddScoped<AnimalFosterPlacementRepository>();
builder.Services.AddScoped<IAnimalMedicalRecordService, AnimalMedicalRecordService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IUserAdminService, UserAdminService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAnimalService, AnimalService>();
builder.Services.AddScoped<IRescateService, RescateService>();
builder.Services.AddScoped<IVolunteerService, VolunteerService>();
builder.Services.AddScoped<IFosterHomeService, FosterHomeService>();
builder.Services.AddScoped<IFosterPlacementService, FosterPlacementService>();
builder.Services.AddScoped<IDonationService, DonationService>();
builder.Services.AddScoped<IAdoptionRequestService, AdoptionRequestService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IAnimalPhotoService, AnimalPhotoService>();
builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
builder.Services.AddScoped<IEmailJsSender, EmailJsSender>();
builder.Services.AddScoped<IRegistrationVerificationService, RegistrationVerificationService>();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("EmailJs", client => client.Timeout = TimeSpan.FromSeconds(15));

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// JWT Authentication
var jwtSigningKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(jwtSigningKey))
{
    throw new InvalidOperationException(
        "Jwt:SigningKey is not configured. Set Jwt__SigningKey in the deployment environment.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        // Un token emitido antes de desactivar la cuenta deja de servir de inmediato,
        // no hasta que expire (Jwt:ExpiryMinutes).
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userId = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                var db = context.HttpContext.RequestServices.GetRequiredService<AnheloPetsDbContext>();
                var active = !string.IsNullOrWhiteSpace(userId)
                    && await db.Users.AnyAsync(u => u.UserId == userId && u.Active);
                if (!active) context.Fail("Cuenta desactivada o inexistente.");
            }
        };
    });

// Supabase Storage
var supabaseUrl = builder.Configuration["Supabase:Url"];
var supabaseServiceKey = builder.Configuration["Supabase:ServiceKey"];
if (string.IsNullOrWhiteSpace(supabaseUrl) || string.IsNullOrWhiteSpace(supabaseServiceKey))
{
    throw new InvalidOperationException(
        "Supabase:Url / Supabase:ServiceKey no configurados. Usa `dotnet user-secrets set Supabase:ServiceKey ...` " +
        "en desarrollo, o Supabase__Url / Supabase__ServiceKey en el entorno de despliegue.");
}

builder.Services.AddHttpClient("Supabase", client =>
{
    client.BaseAddress = new Uri(supabaseUrl);
    client.DefaultRequestHeaders.Add("apikey", supabaseServiceKey);
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {supabaseServiceKey}");
});
builder.Services.AddScoped<ISupabaseStorageService, SupabaseStorageService>();

// Base de datos PostgreSQL
var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(defaultConnection))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured. " +
        "Set ConnectionStrings__DefaultConnection in the deployment environment.");
}

var connectionStringBuilder = new NpgsqlConnectionStringBuilder(defaultConnection);
if (string.IsNullOrWhiteSpace(connectionStringBuilder.SearchPath))
{
    connectionStringBuilder.SearchPath = "anhelopets, public";
}

connectionStringBuilder.Timeout = Math.Max(connectionStringBuilder.Timeout, 15);
connectionStringBuilder.CommandTimeout = Math.Max(connectionStringBuilder.CommandTimeout, 60);


builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditSaveChangesInterceptor>();
builder.Services.AddDbContext<AnheloPetsDbContext>((sp, options) =>
    options
        .UseNpgsql(connectionStringBuilder.ConnectionString, AnheloPetsDbContext.ConfigureNpgsql)
        .AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>()));

// CORS para Vue
builder.Services.AddCors(options =>
{
    options.AddPolicy("VuePolicy", policy =>
    {
        policy.WithOrigins(
                  "https://proyecto-pagina-web-anhelo-pets.vercel.app",
                  "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Rate limiting para endpoints públicos anónimos (p. ej. donaciones y autenticación)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    var isTesting = builder.Environment.IsEnvironment("Testing");

    options.AddPolicy("donations", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = isTesting ? 1000 : 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));

    options.AddPolicy("auth", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = isTesting ? 1000 : 15,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
});

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AnheloPetsDbContext>();
    await db.Database.MigrateAsync();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();



// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("VuePolicy");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (AnheloPetsDbContext db) =>
{
    var canConnect = await db.Database.CanConnectAsync();
    return canConnect
        ? Results.Ok(new { status = "ok", database = "ok" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();

app.MapControllers();

app.Run();

// Expuesto para las pruebas de integración (WebApplicationFactory<Program>).
public partial class Program { }
