using System.Text;
using System.Threading.RateLimiting;
using AddisHousing.Application.Interfaces;
using AddisHousing.Application.Services;
using AddisHousing.Infrastructure.Email;
using AddisHousing.Infrastructure.Payments;
using AddisHousing.Infrastructure.Persistence;
using AddisHousing.Infrastructure.Repositories;
using AddisHousing.Infrastructure.Security;
using AddisHousing.Infrastructure.Services;
using AddisHousing.Infrastructure.Sms;
using AddisHousing.Infrastructure.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Fail fast at startup if Jwt:Key is missing or shorter than 32 characters.
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters. Configure it in .NET user secrets (e.g., dotnet user-secrets set \"Jwt:Key\" \"<32+ char key>\").");
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "AddisHousing";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "AddisHousingClient";

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IEmailOtpRepository, EmailOtpRepository>();
builder.Services.AddScoped<IPasswordResetOtpRepository, PasswordResetOtpRepository>();
builder.Services.AddScoped<IEmailService, MailKitEmailService>();
var useFakeSms = builder.Configuration.GetValue<bool>("Sms:UseFake");
if (useFakeSms && builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<ISmsSender, FakeSmsSender>();
}
else
{
    if (useFakeSms && !builder.Environment.IsDevelopment())
    {
        Console.Error.WriteLine("ERROR: Sms:UseFake is true outside Development environment. Ignoring and using AfroMessageSmsSender.");
    }
    builder.Services.AddHttpClient<ISmsSender, AfroMessageSmsSender>();
}
builder.Services.AddHttpClient<IChapaPaymentService, ChapaPaymentService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<ICheckerService, CheckerService>();
builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<LocalPhotoStorage>();
builder.Services.AddScoped<IListingsService, ListingsService>();
builder.Services.AddScoped<IInquiryService, InquiryService>();
builder.Services.AddScoped<StayRequestService>();
builder.Services.AddScoped<SimulatedRegistryService>();
builder.Services.AddScoped<PriceCheckService>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<IMatchingService, MatchingService>();
builder.Services.AddScoped<IHousingNeedService, HousingNeedService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IVerificationService, VerificationService>();
builder.Services.AddHostedService<VerificationPhotoCleanupService>();
builder.Services.AddHostedService<ListingAvailabilityBackgroundService>();
builder.Services.AddScoped<IAdminModerationService, AdminModerationService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SeekerOnly", policy => policy.RequireClaim("is_seeker", "true"));
    options.AddPolicy("OwnerOnly", policy => policy.RequireClaim("is_owner", "true"));
    options.AddPolicy("AdminOnly", policy => policy.RequireClaim("is_admin", "true"));
    options.AddPolicy("CheckerOnly", policy => policy.RequireClaim("is_checker", "true"));
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("AuthRateLimit", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCors", policy =>
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseCors("FrontendCors");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

await AdminSeeder.SeedAsync(app.Services);

if (app.Environment.IsDevelopment() && args.Contains("--seed-demo"))
{
    await DemoDataSeeder.SeedAsync(app.Services);
    return;
}

app.Run();
