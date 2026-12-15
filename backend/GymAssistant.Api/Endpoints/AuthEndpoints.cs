using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using GymAssistant.Api.Authentication;
using GymAssistant.Api.Data;
using GymAssistant.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Options;

namespace GymAssistant.Api.Endpoints;

public static class AuthEndpoints
{

    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth");
        group.MapPost("/login", async (
            LoginRequest request,
            AppDbContext dbContext,
            HttpResponse response,
            UserManager<ApplicationUser> userManager,
            IRefreshTokenService refreshTokenService,
            IOptions<RefreshTokenOptions> refreshTokenOptions,
            IAccessTokenService tokenService,
            ILoggerFactory loggerFactory) =>
        {
            var log = loggerFactory.CreateLogger("AuthEndpoints");
            var totalStopwatch = Stopwatch.StartNew();
            var operationStopwatch = new Stopwatch();
            var currentStep = "Validation";

            try
            {
                if (string.IsNullOrWhiteSpace(request.Email) ||
                    string.IsNullOrWhiteSpace(request.Password))
                {
                    return Results.BadRequest("Email i hasło są wymagane.");
                }

                currentStep = "FindByEmailAsync";
                operationStopwatch.Restart();

                var user = await userManager.FindByEmailAsync(request.Email);

                operationStopwatch.Stop();
                log.LogInformation(
                    "FindByEmailAsync completed in {ElapsedMs} ms",
                    operationStopwatch.ElapsedMilliseconds);

                if (user is null)
                {
                    return Results.Unauthorized();
                }

                currentStep = "CheckPasswordAsync";
                operationStopwatch.Restart();

                var passwordValid = await userManager.CheckPasswordAsync(
                    user, request.Password);

                operationStopwatch.Stop();
                log.LogInformation(
                    "CheckPasswordAsync completed in {ElapsedMs} ms",
                    operationStopwatch.ElapsedMilliseconds);

                if (!passwordValid)
                {
                    return Results.Unauthorized();
                }

                currentStep = "EmailConfirmationCheck";

                if (!user.EmailConfirmed)
                {
                    return Results.Json(
                        new { code = "EmailNotConfirmed" },
                        statusCode: StatusCodes.Status403Forbidden);
                }


                currentStep = "RefreshTokenGeneration";
                operationStopwatch.Restart();

                var refreshToken = refreshTokenService.GenerateRefreshToken();
                var now = DateTime.UtcNow;
                var expires = now.AddDays(refreshTokenOptions.Value.LifetimeDays);

                dbContext.RefreshTokens.Add(new RefreshToken
                {
                    UserId = user.Id,
                    TokenHash = refreshTokenService.HashRefreshToken(refreshToken),
                    CreatedAtUtc = now,
                    ExpiresAtUtc = expires
                });

                operationStopwatch.Stop();
                log.LogInformation(
                    "RefreshTokenGeneration completed in {ElapsedMs} ms",
                    operationStopwatch.ElapsedMilliseconds);

                currentStep = "SaveChangesAsync";
                operationStopwatch.Restart();

                await dbContext.SaveChangesAsync();

                operationStopwatch.Stop();
                log.LogInformation(
                    "SaveChangesAsync completed in {ElapsedMs} ms",
                    operationStopwatch.ElapsedMilliseconds);

                currentStep = "CreateAccessToken";
                operationStopwatch.Restart();

                var accessToken = tokenService.CreateToken(user);

                operationStopwatch.Stop();
                log.LogInformation(
                    "CreateAccessToken completed in {ElapsedMs} ms",
                    operationStopwatch.ElapsedMilliseconds);

                currentStep = "AppendCookie";

                response.Cookies.Append("refreshToken", refreshToken, new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = expires
                });

                currentStep = "Completed";

                bool termsAccepted = user.TermsAcceptedAt != null 
                    && LegalDocumentVersions.Terms == user.TermsVersion;

                bool privacyPolicyAcknowledged = user.PrivacyPolicyAcknowledgedAt != null 
                    && LegalDocumentVersions.PrivacyPolicy == user.PrivacyPolicyVersion;
                return Results.Ok(new LoginResponse(
                    accessToken.AccessToken,
                    accessToken.ExpiresAtUtc,
                    termsAccepted,
                    privacyPolicyAcknowledged));
            }
            finally
            {
                totalStopwatch.Stop();

                log.LogInformation(
                    "Login handler finished at step {Step} after {ElapsedMs} ms",
                    currentStep,
                    totalStopwatch.ElapsedMilliseconds);
            }
        });

        group.MapPost("/logout", async (
            AppDbContext dbContext,
            IRefreshTokenService refreshTokenService,
            HttpRequest request,
            HttpResponse response
        )=>
        {
            if (!request.Cookies.TryGetValue("refreshToken", out var refreshToken)
            || string.IsNullOrWhiteSpace(refreshToken))
            {
                response.Cookies.Delete("refreshToken");
                return Results.NoContent();
            }
            var now = DateTime.UtcNow;
            var hashedToken = refreshTokenService.HashRefreshToken(refreshToken);
            var activeToken = await dbContext.RefreshTokens
                .FirstOrDefaultAsync(x=>x.TokenHash.SequenceEqual(hashedToken) && x.RevokedAtUtc == null);
            if(activeToken!=null)
            {
                activeToken.RevokedAtUtc = now;
                await dbContext.SaveChangesAsync();
            }
            
            response.Cookies.Delete("refreshToken");
            return Results.NoContent();
        });

        group.MapPost("/refresh", async (
            HttpRequest request,
            HttpResponse response,
            IRefreshTokenService refreshTokenService,
            AppDbContext dbContext,
            UserManager<ApplicationUser> userManager,
            IAccessTokenService accessTokenService,
            IOptions<RefreshTokenOptions> refreshTokenOptions) =>
            {
            if (!request.Cookies.TryGetValue("refreshToken", out var refreshToken)
            || string.IsNullOrWhiteSpace(refreshToken))
            {
                return Results.Unauthorized();
            }
            var hashedToken = refreshTokenService.HashRefreshToken(refreshToken);
            var now = DateTime.UtcNow;       
            var storedToken = await dbContext.RefreshTokens
                .FirstOrDefaultAsync(x=>x.TokenHash.SequenceEqual(hashedToken) 
                && x.ExpiresAtUtc > now 
                && x.RevokedAtUtc == null);
            if(storedToken is null)
            {
                return Results.Unauthorized();
            }

            var user = await userManager.FindByIdAsync(storedToken.UserId.ToString());
            if (user is null)
            {
                return Results.Unauthorized();
            }
            if(user.EmailConfirmed == false)
            {
                return Results.Json(
                    new { code = "EmailNotConfirmed" },
                    statusCode: StatusCodes.Status403Forbidden);
            }

            storedToken.RevokedAtUtc = now;
            var newRefreshToken = refreshTokenService.GenerateRefreshToken();
            var refreshTokenExpires = now.AddDays(refreshTokenOptions.Value.LifetimeDays);

            dbContext.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                TokenHash = refreshTokenService.HashRefreshToken(newRefreshToken),
                CreatedAtUtc = now,
                ExpiresAtUtc = refreshTokenExpires
            });

            await dbContext.SaveChangesAsync();

            response.Cookies.Append("refreshToken", newRefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = refreshTokenExpires
            });


            bool termsAccepted = user.TermsAcceptedAt != null 
                && LegalDocumentVersions.Terms == user.TermsVersion;

            bool privacyPolicyAcknowledged = user.PrivacyPolicyAcknowledgedAt != null 
                && LegalDocumentVersions.PrivacyPolicy == user.PrivacyPolicyVersion;
            var accessToken = accessTokenService.CreateToken(user);
            return Results.Ok(new LoginResponse(
                accessToken.AccessToken,
                accessToken.ExpiresAtUtc,
                termsAccepted,
                privacyPolicyAcknowledged));
            });


        group.MapPost("/forgot-password",async(
        ForgotPasswordRequest request,
        IEmailSender emailSender,
        IConfiguration configuration,
        UserManager<ApplicationUser> userManager
        ) =>
        {
            if(string.IsNullOrWhiteSpace(request.Email))
                return Results.BadRequest("Podanie adresu Email jest wymagane");
            
            
            var user = await userManager.FindByEmailAsync(request.Email);
            if(user !=null)
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(user);
                var url = configuration["Frontend:Origin"];
                var resetLink =
                    $"{url}/reset-password?userId={Uri.EscapeDataString(user.Id.ToString())}&token={Uri.EscapeDataString(token)}";
                await emailSender.SendPasswordResetEmailAsync(user.Email!,resetLink);
            }
            return Results.Ok("Wysłano powiadomienie email, jeśli konto istnieje");        
        });

        group.MapPost("/reset-password", async (
            ResetPasswordRequest request,
            AppDbContext db,
            UserManager<ApplicationUser> userManager
        ) =>
        {
            if(string.IsNullOrWhiteSpace(request.Password) || string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Token))
                return Results.BadRequest("UserId, token i hasło są wymagane.");
            var user = await userManager.FindByIdAsync(request.UserId);
            if(user == null)
                return Results.BadRequest("Nieprawidłowy lub wygasły link resetowania hasła.");

            var res = await userManager.ResetPasswordAsync(user,request.Token,request.Password);
            if (!res.Succeeded)
            {
                return Results.BadRequest(res.Errors.Select(e => new
                {
                    e.Code,
                    e.Description
                }));
            }
            var tokens = await db.RefreshTokens
                .Where(x => x.UserId == user.Id && x.RevokedAtUtc == null)
                .ToListAsync();

            var now = DateTime.UtcNow;

            foreach (var token in tokens)
            {
                token.RevokedAtUtc = now;
            }

            await db.SaveChangesAsync();
            return Results.Ok();
        });


        group.MapPost("/register", async (
            RegisterRequest request,
            IEmailSender emailSender,
            IConfiguration configuration,
            UserManager<ApplicationUser> userManager) =>
        {
            if(request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            {
                return Results.BadRequest(new[] { "Email i hasło są wymagane." });
            }
            if(!request.PrivacyPolicyAcknowledged || !request.TermsAccepted)
            {
                return Results.BadRequest(new[] 
                {
                    "Wymagana jest akceptacja regulaminu oraz potwierdzenie zapoznania się z polityką prywatności."
                });
            }
            if(request.TermsVersion != LegalDocumentVersions.Terms ||
                request.PrivacyPolicyVersion != LegalDocumentVersions.PrivacyPolicy)
            {
                return Results.BadRequest(new[]
                {
                    "Zaakceptowano nieaktualne wersje dokumentów. Odświeź stronę."
                });
            }
            var acceptedAt = DateTime.UtcNow;
            var newUser = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                TermsAcceptedAt = acceptedAt,
                PrivacyPolicyAcknowledgedAt = acceptedAt,
                TermsVersion = LegalDocumentVersions.Terms,
                PrivacyPolicyVersion = LegalDocumentVersions.PrivacyPolicy
            };
            var result = await userManager.CreateAsync(newUser, request.Password);

            if (!result.Succeeded)
            {
                var errors = result.Errors
                    .Where(error => error.Code != "DuplicateUserName")
                    .Select(error => error.Description);

                return Results.BadRequest(errors);
            }
            var activationToken = await userManager.GenerateEmailConfirmationTokenAsync(newUser);
            var url = configuration["Frontend:Origin"];
            var activationLink = 
                    $"{url}/confirm-email?userId={Uri.EscapeDataString(newUser.Id.ToString())}&token={Uri.EscapeDataString(activationToken)}";
            await emailSender.SendEmailConfirmationEmailAsync(newUser.Email!,activationLink);
            return Results.Ok("Wysłano powiadomienie email z linkiem aktywacyjnym.");
        });

        group.MapPost("/resend-confirmation-email", async (
            ResendConfirmationEmailRequest request,
            IEmailSender emailSender,
            IConfiguration configuration,
            UserManager<ApplicationUser> userManager) =>
        {
            if(string.IsNullOrWhiteSpace(request.Email))
                return Results.BadRequest("Podanie adresu Email jest wymagane");
            
            var user = await userManager.FindByEmailAsync(request.Email);
            if(user !=null && !user.EmailConfirmed)
            {
                var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
                var url = configuration["Frontend:Origin"];
                var activationLink = 
                    $"{url}/confirm-email?userId={Uri.EscapeDataString(user.Id.ToString())}&token={Uri.EscapeDataString(token)}";
                await emailSender.SendEmailConfirmationEmailAsync(user.Email!,activationLink);
            }
            return Results.Ok("Wysłano powiadomienie email z linkiem aktywacyjnym, jeśli konto istnieje i nie zostało jeszcze aktywowane.");        
        });

        group.MapPost("/accept-documents",async (
            AcceptDocumentsRequest request,
            AppDbContext db,
            ICurrentUser currentUser
        )=>
        {
            if(string.IsNullOrWhiteSpace(request.PrivacyPolicyVersion) 
            || string.IsNullOrWhiteSpace(request.TermsVersion)
            || request.PrivacyPolicyVersion!=LegalDocumentVersions.PrivacyPolicy || request.TermsVersion!=LegalDocumentVersions.Terms)
                return Results.BadRequest("Wymagane są aktualne wersje regulaminu i polityki prywatności");

            if(!request.TermsAccepted || !request.PrivacyPolicyAcknowledged)
                return Results.BadRequest("Zaakceptuj dokumenty");
            
            var user =await db.Users.FirstOrDefaultAsync(x=>x.Id==currentUser.UserId);
            if(user == null)
            {
                return Results.BadRequest("Użytkownik nie istnieje lub nie spełnia wymagań akceptacji");
            }
            var acceptedAt = DateTime.UtcNow;

            if (user.TermsVersion != request.TermsVersion 
                || user.TermsAcceptedAt == null)
            {
                user.TermsAcceptedAt = acceptedAt;
                user.TermsVersion = LegalDocumentVersions.Terms;
            }
            if(user.PrivacyPolicyVersion != request.PrivacyPolicyVersion
                || user.PrivacyPolicyAcknowledgedAt == null)
            {
                user.PrivacyPolicyAcknowledgedAt = acceptedAt;
                user.PrivacyPolicyVersion = LegalDocumentVersions.PrivacyPolicy;                
            }
            await db.SaveChangesAsync();
            return Results.Ok();
        }).RequireAuthorization();

        group.MapPost("/confirm-email", async (
            ConfirmEmailRequest request,
            UserManager<ApplicationUser> userManager,
            AppDbContext db) =>
        {
            if(string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Token))
                return Results.BadRequest("UserId i token są wymagane.");
            var user = await userManager.FindByIdAsync(request.UserId);
            if(user is null)
                return Results.BadRequest("Nieprawidłowy lub wygasły link aktywacyjny.");
            if(user.EmailConfirmed)
                return Results.Ok("Adres e-mail został już potwierdzony.");
            
            var res = await userManager.ConfirmEmailAsync(user,request.Token);
            if(!res.Succeeded && res.Errors.Any(e=>e.Code == "ConcurrencyFailure"))
            {
                await db.Entry(user).ReloadAsync();
                if (db.Entry(user).State != EntityState.Detached && user.EmailConfirmed)
                {
                    return Results.Ok("Adres e-mail został już potwierdzony.");
                }
            }
            if(!res.Succeeded)
            {
                return Results.BadRequest("Nie udało się potwierdzić adresu e-mail. Link może być nieprawidłowy lub wygasły.");
            }


            return Results.Ok("Adres e-mail został potwierdzony.");
        });

        group.MapGet("/me",async (
        UserManager<ApplicationUser> userManager,
        ICurrentUser currentUser) =>
    {
        var user = await userManager.FindByIdAsync(
            currentUser.UserId.ToString());

        if (user is null || string.IsNullOrWhiteSpace(user.Email))
        {
            return Results.Unauthorized();
        }

        return Results.Ok(
            new AuthMeResponse(user.Id, user.Email));
    })



    
    .RequireAuthorization();
    }


}

public record ResendConfirmationEmailRequest(
    string Email
);

public record ConfirmEmailRequest(
    string UserId,
    string Token
);

public record ForgotPasswordRequest
(
    string Email
);

public record ResetPasswordRequest(
    string UserId,
    string Token,
    string Password
);

public record RegisterRequest
(
    string Email,
    string Password,
    bool TermsAccepted,
    bool PrivacyPolicyAcknowledged,
    string TermsVersion,
    string PrivacyPolicyVersion
);

public record AcceptDocumentsRequest(
    bool TermsAccepted,
    bool PrivacyPolicyAcknowledged,
    string? TermsVersion,
    string? PrivacyPolicyVersion
);
public record AuthMeResponse(
    Guid Id,
    string Email
);

public record LoginRequest(
    string Email,
    string Password
);
public record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    bool TermsAccepted,
    bool PrivacyPolicyAcknowledged
);