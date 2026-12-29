
using GymAssistant.Api.Data;
using GymAssistant.Api.Endpoints;
using GymAssistant.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text;
using GymAssistant.Api.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using GymAssistant.Api.LegalDocuments;
using Microsoft.AspNetCore.Authorization;
using GymAssistant.Api.Authorization;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddSimpleConsole(options =>
{
    options.IncludeScopes = true;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure()));
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();


var frontendOrigin = builder.Configuration["Frontend:Origin"]
    ?? throw new InvalidOperationException(
        "Frontend origin configuration is missing.");
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins(frontendOrigin)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredLength = 8;
        options.Tokens.EmailConfirmationTokenProvider = "EmailConfirmationTokenProvider";
    })
    .AddErrorDescriber<PolishIdentityErrorDescriber>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddTokenProvider<EmailConfirmationTokenProvider<ApplicationUser>>("EmailConfirmationTokenProvider");

var jwtSection = builder.Configuration
    .GetRequiredSection(JwtOptions.SectionName);
var tokenOptionsSection = builder.Configuration
    .GetRequiredSection(RefreshTokenOptions.SectionName);

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(jwtSection)
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.Issuer),
        "JWT issuer is required.")
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.Audience),
        "JWT audience is required.")
    .Validate(
        options => Encoding.UTF8.GetByteCount(options.SigningKey) >= 32,
        "JWT signing key must contain at least 32 bytes.")
    .Validate(
        options => options.AccessTokenLifetimeMinutes is > 0 and <= 1440,
        "JWT access token lifetime must be between 1 and 1440 minutes.")
    .ValidateOnStart();


var jwtOptions = jwtSection.Get<JwtOptions>()
    ?? throw new InvalidOperationException(
        "JWT configuration section is missing.");

builder.Services
    .AddOptions<RefreshTokenOptions>()
    .Bind(tokenOptionsSection)
    .Validate(
        options => options.LifetimeDays is > 0 and <= 90,
        "Refresh token lifetime must be between 1 and 90 days.")
    .ValidateOnStart();

var signingKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(jwtOptions.SigningKey));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,

            ValidateLifetime = true,
            RequireExpirationTime = true,

            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<ILegalDocumentService, LegalDocumentService>();
builder.Services.AddScoped<IAuthorizationHandler, CurrentLegalDocumentsHandler>();
builder.Services.Configure<SmtpOptions>(
    builder.Configuration.GetSection("Smtp"));
builder.Services.AddScoped<IEmailSender, EmailSender>();

builder.Services.AddAuthorization();

builder.Services.AddSingleton<
    IAccessTokenService,
    AccessTokenService>();
    
builder.Services.AddSingleton<
    IRefreshTokenService,
    RefreshTokenService>();

builder.Services.AddSingleton<
    IAuthorizationMiddlewareResultHandler,
    CustomAuthorizationResultHandler>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.CurrentLegalDocuments, policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new CurrentLegalDocumentsRequirement()));
});


var app = builder.Build();

app.UseExceptionHandler();
app.UseCors("Frontend");


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    await DevelopmentUserSeeder.SeedAsync(
        userManager,
        app.Configuration);

    app.MapScalarApiReference();
    app.MapOpenApi();

    app.MapGet("/api/test-error", () =>
    {
        throw new InvalidOperationException("Test exception");
    });
}
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapExercisesEndpoints();
app.MapMuscleGroupsEndpoints();
app.MapWorkoutTemplatesEndpoints();
app.MapWorkoutSessionsEndpoints();
app.MapAuthEndpoints();
app.Run();

public partial class Program { }