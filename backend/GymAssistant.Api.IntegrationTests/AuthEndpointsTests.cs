using System.Net;
using System.Net.Http.Json;
using GymAssistant.Api.Authentication;
using GymAssistant.Api.Configuration;
using GymAssistant.Api.Data;
using GymAssistant.Api.Endpoints;
using GymAssistant.Api.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi;
using Microsoft.VisualBasic;
[Collection("DbCollection")]
public class AuthEndpointsTests : IClassFixture<GymAssistantWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly GymAssistantWebApplicationFactory _factory;
    public AuthEndpointsTests(GymAssistantWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        _factory = factory;
    }

    [Fact]
    public async Task Register_ShouldCreateUser_WhenRequestIsValid()
    {
        //Arrange
        using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var email = Guid.NewGuid().ToString()+"@gmail.com";
        var pass = "Qweqwe123!@#";
        var req = new RegisterRequest(email,pass,true,true,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
        //Act
        Assert.False(await db.Users.AnyAsync(x => x.Email == email));
        var res = await _client.PostAsJsonAsync("/api/auth/register",req);

        //Assert   
        Assert.Equal(System.Net.HttpStatusCode.OK,res.StatusCode);
        db.ChangeTracker.Clear();
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email);

        Assert.NotNull(user);
        Assert.Equal(email,user.Email);
        Assert.Equal(email,user.UserName);
        Assert.True(await userManager.CheckPasswordAsync(user, pass));
    }


    [Fact]
    public async Task Register_ShouldRejectDuplicateEmail()
    {

        //Arrange
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user1 = await UserHelper.CreateUserAsync(userManager);
        Assert.NotNull(user1);
        Assert.NotNull(user1.Email);
        var pass = "Qweqwe123!@#";
        var req = new RegisterRequest(user1.Email,pass,true,true,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
        //Act
        var res = await _client.PostAsJsonAsync("/api/auth/register",req);
        //Assert
        Assert.Equal(HttpStatusCode.BadRequest,res.StatusCode);
        var usersCount = await db.Users.CountAsync(x => x.Email == user1.Email);
        Assert.Equal(1, usersCount);
    }


[Fact]
public async Task Register_ShouldRejectWeakPassword()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    var email = $"{Guid.NewGuid()}@example.com";
    var req = new RegisterRequest(email,"123",true,true,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
       
    // Act
    var response = await _client.PostAsJsonAsync(
        "/api/auth/register", req);

    // Assert
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    Assert.False(await db.Users.AnyAsync(x => x.Email == email));
}


[Theory]
[InlineData(false, true)]
[InlineData(true, false)]
[InlineData(false, false)]
public async Task Register_ShouldRejectMissingLegalAcceptance(
    bool termsAccepted,
    bool privacyPolicyAcknowledged)
    {
            // Arrange
    using var scope = _factory.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var fakeEmailSender = scope.ServiceProvider
        .GetRequiredService<IEmailSender>() as FakeEmailSender;

    Assert.NotNull(fakeEmailSender);

    var email = $"{Guid.NewGuid()}@example.com";
    var req = new RegisterRequest(email,"Password123!",termsAccepted,privacyPolicyAcknowledged,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
       
    // Act
    var response = await _client.PostAsJsonAsync(
        "/api/auth/register", req);
    var text = await response.Content.ReadAsStringAsync();
    //Assert
    Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    Assert.Contains("Wymagana jest akceptacja regulaminu oraz potwierdzenie zapoznania się z polityką prywatności.",text);
    Assert.Null(await userManager.FindByEmailAsync(email));
    Assert.DoesNotContain(fakeEmailSender.SentEmails, x => x.Email == email);
    }


[Theory]
[InlineData("invalid", LegalDocumentVersions.PrivacyPolicy)]
[InlineData(LegalDocumentVersions.Terms, "invalid")]
[InlineData("invalid", "invalid")]
public async Task Register_ShouldRejectInvalidLegalDocumentVersions(
    string termsVersion,
    string privacyPolicyVersion)
{
    using var scope = _factory.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var fakeEmailSender = scope.ServiceProvider
        .GetRequiredService<IEmailSender>() as FakeEmailSender;

    Assert.NotNull(fakeEmailSender);

    var email = $"{Guid.NewGuid()}@example.com";
    var req = new RegisterRequest(email,"Password123!",true,true,termsVersion,privacyPolicyVersion);
       
    // Act
    var response = await _client.PostAsJsonAsync(
        "/api/auth/register", req);
    var text = await response.Content.ReadAsStringAsync();
    //Assert
    Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    Assert.Contains("Zaakceptowano nieaktualne wersje dokumentów. Odświeź stronę.",text);
    Assert.Null(await userManager.FindByEmailAsync(email));
    Assert.DoesNotContain(fakeEmailSender.SentEmails, x => x.Email == email);
}


[Fact]
public async Task Register_ShouldRejectRequestWithoutLegalFields()
{
    //Arrange
    using var scope = _factory.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var fakeEmailSender = scope.ServiceProvider
        .GetRequiredService<IEmailSender>() as FakeEmailSender;

    Assert.NotNull(fakeEmailSender);
    var email = $"{Guid.NewGuid()}@gmail.com";
    var req = new
    {
        Email = email,
        Password = "Password123!"
    };
        // Act
    var response = await _client.PostAsJsonAsync(
        "/api/auth/register", req);
    var text = await response.Content.ReadAsStringAsync();
    //Assert
    Assert.Contains("Wymagana jest akceptacja regulaminu oraz potwierdzenie zapoznania się z polityką prywatności.",text);
    Assert.Null(await userManager.FindByEmailAsync(email));
    Assert.DoesNotContain(fakeEmailSender.SentEmails, x => x.Email == email);
    Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);       
}


[Fact]
public async Task Register_ShouldPersistLegalAcceptance()
{
    //Arrange
    using var scope = _factory.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var fakeEmailSender = scope.ServiceProvider
        .GetRequiredService<IEmailSender>() as FakeEmailSender;

    Assert.NotNull(fakeEmailSender);

    var email = $"{Guid.NewGuid()}@example.com";
    var req = new RegisterRequest(email,"Password123!",true,true,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
       
       
    // Act
    var before = DateTime.UtcNow;
    var response = await _client.PostAsJsonAsync(
        "/api/auth/register", req);
    var after = DateTime.UtcNow;
    //Assert
    Assert.Equal(HttpStatusCode.OK,response.StatusCode);
    var user = await userManager.FindByEmailAsync(email);
    Assert.NotNull(user);
    Assert.Contains(fakeEmailSender.SentEmails, x => x.Email == email);
    Assert.NotNull(user.TermsAcceptedAt);
    Assert.NotNull(user.PrivacyPolicyAcknowledgedAt);

    Assert.Equal(LegalDocumentVersions.PrivacyPolicy, user.PrivacyPolicyVersion);
    Assert.Equal(LegalDocumentVersions.Terms, user.TermsVersion);

    Assert.Equal(user.TermsAcceptedAt, user.PrivacyPolicyAcknowledgedAt);
    Assert.InRange(user.TermsAcceptedAt.Value, before, after);
}

[Theory]
[InlineData("", "Password123!")]
[InlineData("test@example.com", "")]
[InlineData("", "")]
[InlineData(" ", "Password123!")]
public async Task Login_WithEmptyFields_ShouldReturnBadRequest(
    string email, string password)
{
    // Arrange
    var request = new LoginRequest(email, password);

    // Act
    var response = await _client.PostAsJsonAsync("/api/auth/login", request);

    // Assert
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
}

[Fact]
public async Task Login_WhenUserDoesNotExist_ShouldReturnUnauthorized()
{
    // Arrange
    var email = $"{Guid.NewGuid()}@example.com";
    var request = new LoginRequest(email, "Password123!");

    // Act
    var response = await _client.PostAsJsonAsync("/api/auth/login", request);

    // Assert
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    Assert.False(response.Headers.Contains("Set-Cookie"));
}

[Fact]
public async Task Login_WithInvalidPassword_ShouldReturnUnauthorized()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    var user = await UserHelper.CreateUserAsync(userManager);
    var request = new LoginRequest(user.Email!, "WrongPassword123!");

    // Act
    var response = await _client.PostAsJsonAsync("/api/auth/login", request);

    // Assert
    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    Assert.False(response.Headers.Contains("Set-Cookie"));

    var tokenCount = await db.RefreshTokens
        .CountAsync(x => x.UserId == user.Id);

    Assert.Equal(0, tokenCount);
}

[Fact]
public async Task Login_WithValidCredentials_ShouldReturnAccessTokenAndExpiration()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    var password = "Password123!";
    var user = await UserHelper.CreateUserAsync(userManager, password);
    var request = new LoginRequest(user.Email!, password);

    // Act
    var response = await _client.PostAsJsonAsync("/api/auth/login", request);

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    var loginResponse = await response.Content.ReadFromJsonAsync<LoginResponse>();

    Assert.NotNull(loginResponse);
    Assert.False(string.IsNullOrWhiteSpace(loginResponse.AccessToken));
    Assert.True(loginResponse.ExpiresAtUtc > DateTime.UtcNow);
}

[Fact]
public async Task Login_WithValidCredentials_ShouldCreateRefreshTokenInDatabase()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var refreshTokenService = scope.ServiceProvider.GetRequiredService<IRefreshTokenService>();

    var password = "Password123!";
    var user = await UserHelper.CreateUserAsync(userManager, password);
    var request = new LoginRequest(user.Email!, password);

    // Act
    var response = await _client.PostAsJsonAsync("/api/auth/login", request);

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    var tokens = await db.RefreshTokens
        .Where(x => x.UserId == user.Id)
        .ToListAsync();

    var storedToken = Assert.Single(tokens);

    Assert.NotNull(storedToken.TokenHash);
    Assert.NotEmpty(storedToken.TokenHash);
    Assert.True(storedToken.ExpiresAtUtc > storedToken.CreatedAtUtc);

    Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));

    var cookie = Assert.Single(
        cookies,
        x => x.StartsWith("refreshToken="));

    var rawToken = cookie.Split(';')[0]
        .Substring("refreshToken=".Length);

    var expectedHash = refreshTokenService.HashRefreshToken(rawToken);

    Assert.True(expectedHash.SequenceEqual(storedToken.TokenHash));
    Assert.Equal(
        refreshTokenService.HashRefreshToken(rawToken),
        storedToken.TokenHash);
}

[Fact]
public async Task Login_WithValidCredentials_ShouldSetSecureHttpOnlyCookie()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

    var password = "Password123!";
    var user = await UserHelper.CreateUserAsync(userManager, password);
    var request = new LoginRequest(user.Email!, password);

    // Act
    var response = await _client.PostAsJsonAsync("/api/auth/login", request);

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));

    var cookie = Assert.Single(
        cookies,
        x => x.StartsWith("refreshToken="));

    Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
    Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
}


[Theory]
[InlineData("")]
[InlineData(" ")]
[InlineData("   ")]
public async Task ForgotPassword_WithEmptyEmail_ShouldReturnBadRequest(
    string email)
{
    // Arrange
    var request = new ForgotPasswordRequest(email);

    // Act
    var response = await _client.PostAsJsonAsync(
        "/api/auth/forgot-password", request);

    // Assert
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
}

[Fact]
public async Task ForgotPassword_WhenUserDoesNotExist_ShouldReturnOk()
{
    // Arrange
    var email = $"{Guid.NewGuid()}@example.com";
    var request = new ForgotPasswordRequest(email);

    // Act
    var response = await _client.PostAsJsonAsync(
        "/api/auth/forgot-password", request);

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
}

[Fact]
public async Task ForgotPassword_ShouldReturnSameResponse_ForExistingAndNonExistingUser()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var user = await UserHelper.CreateUserAsync(userManager);
    var unknownEmail = $"{Guid.NewGuid()}@example.com";

    // Act
    var existingResponse = await _client.PostAsJsonAsync(
        "/api/auth/forgot-password",
        new ForgotPasswordRequest(user.Email!));

    var unknownResponse = await _client.PostAsJsonAsync(
        "/api/auth/forgot-password",
        new ForgotPasswordRequest(unknownEmail));

    // Assert
    Assert.Equal(HttpStatusCode.OK, existingResponse.StatusCode);
    Assert.Equal(existingResponse.StatusCode, unknownResponse.StatusCode);

    var existingBody = await existingResponse.Content.ReadAsStringAsync();
    var unknownBody = await unknownResponse.Content.ReadAsStringAsync();

    Assert.Equal(existingBody, unknownBody);
}

[Fact]
public async Task ForgotPassword_WhenUserExists_ShouldSendResetEmail()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var fakeEmailSender = scope.ServiceProvider
        .GetRequiredService<IEmailSender>() as FakeEmailSender;

    Assert.NotNull(fakeEmailSender);

    var user = await UserHelper.CreateUserAsync(userManager);

    // Act
    var response = await _client.PostAsJsonAsync(
        "/api/auth/forgot-password",
        new ForgotPasswordRequest(user.Email!));

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    var sentEmail = Assert.Single(
        fakeEmailSender.SentEmails,
        x => x.Email == user.Email);

    Assert.Contains("/reset-password?", sentEmail.Link);

    var uri = new Uri(sentEmail.Link);
    var query = QueryHelpers.ParseQuery(uri.Query);

    var userId = query["userId"].ToString();
    var token = query["token"].ToString();
   
    Assert.Equal(user.Id.ToString(), userId);
    Assert.False(string.IsNullOrWhiteSpace(token));

    var tokenValid = await userManager.VerifyUserTokenAsync(
        user,
        userManager.Options.Tokens.PasswordResetTokenProvider,
        UserManager<ApplicationUser>.ResetPasswordTokenPurpose,
        token);

    Assert.True(tokenValid);
}

[Fact]
public async Task ForgotPassword_WhenUserDoesNotExist_ShouldNotSendEmail()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();

    var fakeEmailSender = scope.ServiceProvider
        .GetRequiredService<IEmailSender>() as FakeEmailSender;

    Assert.NotNull(fakeEmailSender);

    var email = $"{Guid.NewGuid()}@example.com";

    // Act
    var response = await _client.PostAsJsonAsync(
        "/api/auth/forgot-password",
        new ForgotPasswordRequest(email));

    // Assert
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    Assert.DoesNotContain(
        fakeEmailSender.SentEmails,
        x => x.Email == email);
}


[Fact]
public async Task ResetPassword_ShouldChangePassword_WhenOK()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var emailSender = (FakeEmailSender)scope.ServiceProvider
        .GetRequiredService<IEmailSender>();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var user = await UserHelper.CreateUserAsync(userManager);

    var oldPassword = "Password123!";
    var newPassword = "MyStrongNewPassword!123";

    Assert.True(await userManager.CheckPasswordAsync(user, oldPassword));

    // Act - Generate reset link
    var forgotResponse = await _client.PostAsJsonAsync(
        "/api/auth/forgot-password",
        new ForgotPasswordRequest(user.Email!));

    Assert.Equal(HttpStatusCode.OK, forgotResponse.StatusCode);

    var emailFromFake = Assert.Single(
        emailSender.SentEmails,
        x => x.Email == user.Email);

    var uri = new Uri(emailFromFake.Link);
    var query = QueryHelpers.ParseQuery(uri.Query);

    var userId = query["userId"].ToString();
    var token = query["token"].ToString();

    Assert.Equal(user.Id.ToString(), userId);
    Assert.False(string.IsNullOrWhiteSpace(token));

    // Act - Reset password
    var resetRequest = new ResetPasswordRequest(
        userId, token, newPassword);

    var resetResponse = await _client.PostAsJsonAsync(
        "/api/auth/reset-password", resetRequest);

    // Assert
    Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);

    // Reload user from database
    db.ChangeTracker.Clear();
    var updatedUser = await userManager.FindByIdAsync(user.Id.ToString());

    Assert.NotNull(updatedUser);

    Assert.False(
        await userManager.CheckPasswordAsync(updatedUser, oldPassword));

    Assert.True(
        await userManager.CheckPasswordAsync(updatedUser, newPassword));
}


[Fact]
public async Task ResetPassword_ShouldRevokeAllActiveRefreshTokens_WhenSuccessful()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var emailSender = (FakeEmailSender)scope.ServiceProvider
        .GetRequiredService<IEmailSender>();

    var password = "Password123!";
    var user = await UserHelper.CreateUserAsync(userManager, password);

    var loginRequest = new LoginRequest(user.Email!, password);

    // Create two active sessions
    var loginResponse1 = await _client.PostAsJsonAsync(
        "/api/auth/login", loginRequest);

    var loginResponse2 = await _client.PostAsJsonAsync(
        "/api/auth/login", loginRequest);

    Assert.Equal(HttpStatusCode.OK, loginResponse1.StatusCode);
    Assert.Equal(HttpStatusCode.OK, loginResponse2.StatusCode);

    var tokensBefore = await db.RefreshTokens
        .Where(x => x.UserId == user.Id)
        .AsNoTracking()
        .ToListAsync();

    Assert.Equal(2, tokensBefore.Count);
    Assert.All(tokensBefore, x => Assert.Null(x.RevokedAtUtc));

    // Generate password reset link
    var forgotResponse = await _client.PostAsJsonAsync(
        "/api/auth/forgot-password",
        new ForgotPasswordRequest(user.Email!));

    Assert.Equal(HttpStatusCode.OK, forgotResponse.StatusCode);

    var sentEmail = Assert.Single(
        emailSender.SentEmails,
        x => x.Email == user.Email);

    var uri = new Uri(sentEmail.Link);
    var query = QueryHelpers.ParseQuery(uri.Query);

    var userId = query["userId"].ToString();
    var token = query["token"].ToString();

    Assert.Equal(user.Id.ToString(), userId);
    Assert.False(string.IsNullOrWhiteSpace(token));

    // Act
    var resetResponse = await _client.PostAsJsonAsync(
        "/api/auth/reset-password",
        new ResetPasswordRequest(
            userId,
            token,
            "MyStrongNewPassword!123"));

    // Assert
    Assert.Equal(HttpStatusCode.OK, resetResponse.StatusCode);

    var tokensAfter = await db.RefreshTokens
        .Where(x => x.UserId == user.Id)
        .AsNoTracking()
        .ToListAsync();

    Assert.Equal(2, tokensAfter.Count);

    Assert.All(tokensAfter, x =>
    {
        Assert.NotNull(x.RevokedAtUtc);
        Assert.True(x.RevokedAtUtc <= DateTime.UtcNow);
    });
}


[Fact]
public async Task ResetPassword_ShouldNotRevokeRefreshTokens_WhenTokenIsInvalid()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();

    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var password = "Password123!";
    var user = await UserHelper.CreateUserAsync(userManager, password);

    var loginResponse = await _client.PostAsJsonAsync(
        "/api/auth/login",
        new LoginRequest(user.Email!, password));

    Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

    var invalidToken = Guid.NewGuid().ToString();

    // Act
    var response = await _client.PostAsJsonAsync(
        "/api/auth/reset-password",
        new ResetPasswordRequest(
            user.Id.ToString(),
            invalidToken,
            "MyStrongNewPassword!123"));

    // Assert
    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

    var refreshToken = await db.RefreshTokens
        .AsNoTracking()
        .SingleAsync(x => x.UserId == user.Id);

    Assert.Null(refreshToken.RevokedAtUtc);

    db.ChangeTracker.Clear();

    var updatedUser = await userManager.FindByIdAsync(user.Id.ToString());

    Assert.NotNull(updatedUser);
    Assert.True(await userManager.CheckPasswordAsync(updatedUser, password));
}


[Fact]
public async Task ResetPassword_ShouldRejectAlreadyUsedToken()
{
    // Arrange
    using var scope = _factory.Services.CreateScope();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    var fakeEmailSender = (FakeEmailSender)scope.ServiceProvider
        .GetRequiredService<IEmailSender>();

    var user = await UserHelper.CreateUserAsync(userManager);

    var firstPassword = "MyNewStrongPassword123!";
    var secondPassword = "MyNewStrongPassword456@";

    // Generate reset token
    var forgotResponse = await _client.PostAsJsonAsync(
        "/api/auth/forgot-password",
        new ForgotPasswordRequest(user.Email!));

    Assert.Equal(HttpStatusCode.OK, forgotResponse.StatusCode);

    var sentEmail = Assert.Single(
        fakeEmailSender.SentEmails,
        x => x.Email == user.Email);

    var uri = new Uri(sentEmail.Link);
    var query = QueryHelpers.ParseQuery(uri.Query);

    var userId = query["userId"].ToString();
    var token = query["token"].ToString();

    Assert.Equal(user.Id.ToString(), userId);
    Assert.False(string.IsNullOrWhiteSpace(token));

    // Act - First password reset
    var firstResponse = await _client.PostAsJsonAsync(
        "/api/auth/reset-password",
        new ResetPasswordRequest(userId, token, firstPassword));

    // Act - Reuse the same token
    var secondResponse = await _client.PostAsJsonAsync(
        "/api/auth/reset-password",
        new ResetPasswordRequest(userId, token, secondPassword));

    // Assert
    Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
    Assert.Equal(HttpStatusCode.BadRequest, secondResponse.StatusCode);

    db.ChangeTracker.Clear();

    var updatedUser = await userManager.FindByIdAsync(user.Id.ToString());

    Assert.NotNull(updatedUser);

    Assert.True(
        await userManager.CheckPasswordAsync(updatedUser, firstPassword));

    Assert.False(
        await userManager.CheckPasswordAsync(updatedUser, secondPassword));

    Assert.False(
        await userManager.CheckPasswordAsync(updatedUser, "Password123!"));
}

    [Fact]
    public async Task ResetPassword_ShouldRejectExpiredToken()
    {
        using(var secondFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.Configure<DataProtectionTokenProviderOptions>(options =>
                {
                    options.TokenLifespan = TimeSpan.FromSeconds(1);
                });
            });
        }))
        {
            using var scope = secondFactory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            string oldPassword = "Password123!";
            string newPassword = "NewPassword123!";
            var user = await UserHelper.CreateUserAsync(userManager, oldPassword);
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            
            
            using var client = secondFactory.CreateClient();
            var resetRequest = new ResetPasswordRequest(user.Id.ToString(), token, newPassword);
            // Simulate token expiration by waiting for a short duration
            await Task.Delay(TimeSpan.FromSeconds(2));
            var resetResponse = await client.PostAsJsonAsync("/api/auth/reset-password", resetRequest);
            Assert.Equal(HttpStatusCode.BadRequest, resetResponse.StatusCode);
            using var scope2 = secondFactory.Services.CreateScope();
            var userManager2 = scope2.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user2 = await userManager2.FindByIdAsync(user.Id.ToString());
            Assert.NotNull(user2);
            Assert.False(await userManager2.CheckPasswordAsync(user2, newPassword));
            Assert.True(await userManager2.CheckPasswordAsync(user2, oldPassword));
            var responseBody = await resetResponse.Content.ReadAsStringAsync();
            Assert.Contains("InvalidToken", responseBody);
        }
    }

    [Fact]
    public async Task EmailConfirmation_ShouldRejectExpiredToken()
    {
         using(var secondFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.Configure<EmailConfirmationTokenProviderOptions>(options =>
                {
                    options.TokenLifespan = TimeSpan.FromSeconds(1);
                });
            });
        }))
        {
            using var scope = secondFactory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await UserHelper.CreateUserAsync(userManager,confirmEmail:false);
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            using var client = secondFactory.CreateClient();
            Assert.False(user.EmailConfirmed);
            var request = new ConfirmEmailRequest(user.Id.ToString(),token);
            await Task.Delay(TimeSpan.FromSeconds(2));
            var res = await client.PostAsJsonAsync("/api/auth/confirm-email",request);
            using var verificationScope = secondFactory.Services.CreateScope();
            var verificationUserManager = verificationScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var verificationUser = await verificationUserManager.FindByIdAsync(user.Id.ToString());
            Assert.NotNull(verificationUser);
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
            Assert.False(verificationUser.EmailConfirmed);
            Assert.Contains("Nie udało się potwierdzić adresu e-mail.",await res.Content.ReadAsStringAsync());

        }
    }

    [Fact]
    public async Task EmailConfirmation_ShouldConfirmEmail_WhenTokenIsValid()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager,confirmEmail:false);
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        using var client = _factory.CreateClient();
        Assert.False(user.EmailConfirmed);
        var request = new ConfirmEmailRequest(user.Id.ToString(),token);
        var res = await client.PostAsJsonAsync("/api/auth/confirm-email",request);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationUserManager = verificationScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var verificationUser = await verificationUserManager.FindByIdAsync(user.Id.ToString());
        Assert.NotNull(verificationUser);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.True(verificationUser.EmailConfirmed);
    }

    [Fact]
    public async Task EmailConfirmation_ShouldRejectInvalidToken()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager,confirmEmail:false);
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        using var client = _factory.CreateClient();
        Assert.False(user.EmailConfirmed);
        var request = new ConfirmEmailRequest(user.Id.ToString(),token+"111");
        var res = await client.PostAsJsonAsync("/api/auth/confirm-email",request);
        using var verificationScope = _factory.Services.CreateScope();
        var verificationUserManager = verificationScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var verificationUser = await verificationUserManager.FindByIdAsync(user.Id.ToString());
        Assert.NotNull(verificationUser);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.False(verificationUser.EmailConfirmed);
    }

    [Fact]
    public async Task EmailConfirmation_ShouldReturnOk_WhenAlreadyConfirmed()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = await UserHelper.CreateUserAsync(
            userManager, confirmEmail: false);

        var token = await userManager
            .GenerateEmailConfirmationTokenAsync(user);

        using var client = _factory.CreateClient();
        var request = new ConfirmEmailRequest(user.Id.ToString(), token);

        var firstResponse = await client.PostAsJsonAsync(
            "/api/auth/confirm-email", request);

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);

        var secondResponse = await client.PostAsJsonAsync(
            "/api/auth/confirm-email", request);

        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);

        Assert.Contains(
            "Adres e-mail został już potwierdzony.",
            await secondResponse.Content.ReadAsStringAsync());

        using var verificationScope = _factory.Services.CreateScope();
        var verificationUserManager = verificationScope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var updatedUser = await verificationUserManager
            .FindByIdAsync(user.Id.ToString());

        Assert.NotNull(updatedUser);
        Assert.True(updatedUser.EmailConfirmed);
    }

    [Fact]
    public async Task Login_ShouldRejectUnconfirmedUser()
    {
        const string password = "Password123!";

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = await UserHelper.CreateUserAsync(
            userManager, password, confirmEmail: false);

        using var client = _factory.CreateClient();

        var request = new LoginRequest(user.Email!, password);

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Contains(
            "EmailNotConfirmed",
            await response.Content.ReadAsStringAsync());

        Assert.False(response.Headers.Contains("Set-Cookie"));

        using var verificationScope = _factory.Services.CreateScope();
        var db = verificationScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Assert.False(await db.RefreshTokens
            .AnyAsync(x => x.UserId == user.Id));
    }

    [Fact]
    public async Task Refresh_ShouldRejectUnconfirmedUser()
    {
        const string password = "Password123!";

        using var scope = _factory.Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = await UserHelper.CreateUserAsync(
            userManager, password, confirmEmail: true);

        using var client = _factory.CreateTrustedClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false
            });

        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(user.Email!, password));

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        Assert.True(loginResponse.Headers.TryGetValues(
            "Set-Cookie", out var cookies));

        var cookie = Assert.Single(
            cookies, x => x.StartsWith("refreshToken="));

        user.EmailConfirmed = false;

        var updateResult = await userManager.UpdateAsync(user);
        Assert.True(updateResult.Succeeded);

        using var request = new HttpRequestMessage(
            HttpMethod.Post, "/api/auth/refresh");

        request.Headers.Add("Cookie", cookie.Split(';')[0]);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Contains(
            "EmailNotConfirmed",
            await response.Content.ReadAsStringAsync());

        Assert.False(response.Headers.Contains("Set-Cookie"));

        using var verificationScope = _factory.Services.CreateScope();

        var db = verificationScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var tokens = await db.RefreshTokens
            .Where(x => x.UserId == user.Id)
            .ToListAsync();

        Assert.Single(tokens);
    }

    [Fact]
    public async Task EmailConfirmationTokenExpiration_ShouldNotAffectPasswordResetToken()
    {
        using var secondFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                services.Configure<EmailConfirmationTokenProviderOptions>(
                    options =>
                    {
                        options.TokenLifespan = TimeSpan.FromSeconds(1);
                    });

                services.Configure<DataProtectionTokenProviderOptions>(
                    options =>
                    {
                        options.TokenLifespan = TimeSpan.FromMinutes(5);
                    });
            });
        });

        using var scope = secondFactory.Services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var user = await UserHelper.CreateUserAsync(
            userManager, confirmEmail: false);

        var confirmationToken = await userManager
            .GenerateEmailConfirmationTokenAsync(user);

        var passwordResetToken = await userManager
            .GeneratePasswordResetTokenAsync(user);

        await Task.Delay(TimeSpan.FromSeconds(2));

        var confirmationTokenValid = await userManager.VerifyUserTokenAsync(
            user,
            userManager.Options.Tokens.EmailConfirmationTokenProvider,
            UserManager<ApplicationUser>.ConfirmEmailTokenPurpose,
            confirmationToken);

        var passwordResetTokenValid = await userManager.VerifyUserTokenAsync(
            user,
            userManager.Options.Tokens.PasswordResetTokenProvider,
            UserManager<ApplicationUser>.ResetPasswordTokenPurpose,
            passwordResetToken);

        Assert.False(confirmationTokenValid);
        Assert.True(passwordResetTokenValid);
    }


    [Fact]
    public async Task EmailConfirmation_ShouldHandleConcurrentRequests()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager,confirmEmail:false);
        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        var token2 = await userManager.GenerateEmailConfirmationTokenAsync(user);
        using var client = _factory.CreateClient();
        Assert.False(user.EmailConfirmed);
        var request = new ConfirmEmailRequest(user.Id.ToString(),token);
        var request2 = new ConfirmEmailRequest(user.Id.ToString(),token);
        var res = client.PostAsJsonAsync("/api/auth/confirm-email",request);
        var res2 = client.PostAsJsonAsync("/api/auth/confirm-email",request2);
        var col = await Task.WhenAll(res,res2);
        
        using var verificationScope = _factory.Services.CreateScope();
        var verificationUserManager = verificationScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var verificationUser = await verificationUserManager.FindByIdAsync(user.Id.ToString());
        Assert.NotNull(verificationUser);
        Assert.All(col, response =>Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.True(verificationUser.EmailConfirmed);
    }

    [Fact]
    public async Task ResendConfirmationEmail_ShouldSendEmail_WhenUserIsUnconfirmed()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager,confirmEmail:false);
        var fakeEmailSender = (FakeEmailSender)scope.ServiceProvider.GetRequiredService<IEmailSender>();
        
        var res = await _client.PostAsJsonAsync("/api/auth/resend-confirmation-email",new ResendConfirmationEmailRequest(user.Email!));
        Assert.Equal(HttpStatusCode.OK,res.StatusCode);

        var sentEmail = Assert.Single(
            fakeEmailSender.SentEmails,
            x => x.Email == user.Email);

        Assert.Contains("/confirm-email?", sentEmail.Link);

        var uri = new Uri(sentEmail.Link);
        var query = QueryHelpers.ParseQuery(uri.Query);

        var userId = query["userId"].ToString();
        var token = query["token"].ToString();
    
        Assert.Equal(user.Id.ToString(), userId);
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.False(user.EmailConfirmed);
        var result = await userManager.ConfirmEmailAsync(user, token);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task ResendConfirmationEmail_ShouldNotSendEmail_WhenUserIsConfirmed()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager);
        Assert.True(user.EmailConfirmed);
        var request = new ResendConfirmationEmailRequest(user.Email!);
        var fakeEmailSender = (FakeEmailSender)scope.ServiceProvider.GetRequiredService<IEmailSender>();
        var res = await _client.PostAsJsonAsync("/api/auth/resend-confirmation-email",request);
        Assert.Equal(HttpStatusCode.OK,res.StatusCode);
        Assert.DoesNotContain(fakeEmailSender.SentEmails,x=>x.Email==user.Email);
    }

    
    [Fact]
    public async Task ResendConfirmationEmail_ShouldNotSendEmail_WhenUserDoesNotExist()
    {
        using var scope = _factory.Services.CreateScope();
        var email = $"{Guid.NewGuid()}@example.com";
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await userManager.FindByEmailAsync(email));
        var request = new ResendConfirmationEmailRequest(email);
        var fakeEmailSender = (FakeEmailSender)scope.ServiceProvider.GetRequiredService<IEmailSender>();
        var res = await _client.PostAsJsonAsync("/api/auth/resend-confirmation-email",request);
        Assert.Equal(HttpStatusCode.OK,res.StatusCode);
        Assert.DoesNotContain(fakeEmailSender.SentEmails,x=>x.Email==email);
    }

    [Fact]
    public async Task ResendConfirmationEmail_ShouldReturnSameResponse_ForAllAccountStates()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var userConfirmed = await UserHelper.CreateUserAsync(userManager, confirmEmail:true);
        var userNotConfirmed = await UserHelper.CreateUserAsync(userManager,confirmEmail:false);
        var email = $"{Guid.NewGuid()}@example.com";

        var reqConfirmed = new ResendConfirmationEmailRequest(userConfirmed.Email!);
        var reqNotConfirmed = new ResendConfirmationEmailRequest(userNotConfirmed.Email!);
        var reqNotExist = new ResendConfirmationEmailRequest(email); 
        var resConfirmed = await _client.PostAsJsonAsync("/api/auth/resend-confirmation-email",reqConfirmed);
        var resNotConfirmed = await _client.PostAsJsonAsync("/api/auth/resend-confirmation-email",reqNotConfirmed);
        var resNotExist = await _client.PostAsJsonAsync("/api/auth/resend-confirmation-email",reqNotExist);
        var col = new HttpResponseMessage[]
        {
            resConfirmed,resNotConfirmed,resNotExist
        };
        Assert.All(col,x => Assert.Equal(HttpStatusCode.OK,x.StatusCode));
        var confirmedBody = await resConfirmed.Content.ReadAsStringAsync();
        var notConfirmedBody = await resNotConfirmed.Content.ReadAsStringAsync();
        var notExistBody = await resNotExist.Content.ReadAsStringAsync();

        Assert.Equal(confirmedBody, notConfirmedBody);
        Assert.Equal(confirmedBody, notExistBody);
    
    }

    [Fact]
    public async Task AcceptDocuments_ShouldUpdateUserLegalDocuments_WhenRequestIsValid()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager, termsAccepted:false,privacyPolicyAcknowledged:false);
        var tokenService = scope.ServiceProvider.GetRequiredService<IAccessTokenService>();
        var req = new AcceptDocumentsRequest(true,true,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
        AuthHelper.AuthorizeClient(_client,user,tokenService);
        Assert.Null(user.TermsAcceptedAt);
        Assert.Null(user.PrivacyPolicyAcknowledgedAt);
        Assert.Null(user.TermsVersion);
        Assert.Null(user.PrivacyPolicyVersion);

        var res = await _client.PostAsJsonAsync("/api/auth/accept-documents",req);
        Assert.Equal(HttpStatusCode.OK,res.StatusCode);
        db.ChangeTracker.Clear();
        var userAfter = await db.Users.FirstOrDefaultAsync(x=>x.Id==user.Id);
        Assert.NotNull(userAfter);
        Assert.NotNull(userAfter.TermsAcceptedAt);
        Assert.NotNull(userAfter.PrivacyPolicyAcknowledgedAt);
        Assert.Equal(LegalDocumentVersions.Terms,userAfter.TermsVersion);
        Assert.Equal(LegalDocumentVersions.PrivacyPolicy,userAfter.PrivacyPolicyVersion);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task AcceptDocuments_ShouldReturnBadRequest_WhenDocumentsAreNotAccepted(
        bool termsAccepted,
        bool privacyPolicyAcknowledged)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager, termsAccepted:false,privacyPolicyAcknowledged:false);
        var tokenService = scope.ServiceProvider.GetRequiredService<IAccessTokenService>();
        var req = new AcceptDocumentsRequest(termsAccepted,privacyPolicyAcknowledged,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
        AuthHelper.AuthorizeClient(_client,user,tokenService);
        Assert.Null(user.TermsAcceptedAt);
        Assert.Null(user.PrivacyPolicyAcknowledgedAt);
        Assert.Null(user.TermsVersion);
        Assert.Null(user.PrivacyPolicyVersion);

        var res = await _client.PostAsJsonAsync("/api/auth/accept-documents",req);
        Assert.Equal(HttpStatusCode.BadRequest,res.StatusCode);
        string responseBody = await res.Content.ReadAsStringAsync();
        Assert.Contains("Zaakceptuj dokumenty",responseBody);
        db.ChangeTracker.Clear();
        var userAfter = await db.Users.FirstOrDefaultAsync(x=>x.Id==user.Id);
        Assert.NotNull(userAfter);
        Assert.Null(userAfter.TermsAcceptedAt);
        Assert.Null(userAfter.PrivacyPolicyAcknowledgedAt);
        Assert.Null(userAfter.TermsVersion);
        Assert.Null(userAfter.PrivacyPolicyVersion);
    }

    [Theory]
    [InlineData("outdated", LegalDocumentVersions.PrivacyPolicy)]
    [InlineData(LegalDocumentVersions.Terms, "outdated")]
    [InlineData("outdated", "outdated")]
    [InlineData("", LegalDocumentVersions.PrivacyPolicy)]
    [InlineData(LegalDocumentVersions.Terms, "")]
    [InlineData(null, LegalDocumentVersions.PrivacyPolicy)]
    [InlineData(LegalDocumentVersions.Terms, null)]
    [InlineData("   ", LegalDocumentVersions.PrivacyPolicy)]
    [InlineData(LegalDocumentVersions.Terms, "   ")]
    public async Task AcceptDocuments_ShouldReturnBadRequest_WhenDocumentVersionsAreInvalid(
        string? termsVersion,
        string? privacyPolicyVersion)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager, termsAccepted:false,privacyPolicyAcknowledged:false);
        var tokenService = scope.ServiceProvider.GetRequiredService<IAccessTokenService>();
        var req = new AcceptDocumentsRequest(true,true,termsVersion,privacyPolicyVersion);
        AuthHelper.AuthorizeClient(_client,user,tokenService);
        Assert.Null(user.TermsAcceptedAt);
        Assert.Null(user.PrivacyPolicyAcknowledgedAt);
        Assert.Null(user.TermsVersion);
        Assert.Null(user.PrivacyPolicyVersion);

        var res = await _client.PostAsJsonAsync("/api/auth/accept-documents",req);
        Assert.Equal(HttpStatusCode.BadRequest,res.StatusCode);
        var responseBody = await res.Content.ReadFromJsonAsync<string>();
        Assert.Contains("Wymagane są aktualne wersje regulaminu i polityki prywatności",responseBody);
        db.ChangeTracker.Clear();
        var userAfter = await db.Users.FirstOrDefaultAsync(x=>x.Id==user.Id);
        Assert.NotNull(userAfter);
        Assert.Null(userAfter.TermsAcceptedAt);
        Assert.Null(userAfter.PrivacyPolicyAcknowledgedAt);
        Assert.Null(userAfter.TermsVersion);
        Assert.Null(userAfter.PrivacyPolicyVersion);
    }
    [Fact]
    public async Task AcceptDocuments_ShouldReturnUnauthorized_WhenUserIsNotAuthenticated()
    {
        var req = new AcceptDocumentsRequest(true,true,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
        var res = await _client.PostAsJsonAsync("/api/auth/accept-documents",req);
        Assert.Equal(HttpStatusCode.Unauthorized,res.StatusCode); 
    }
    [Fact]
    public async Task AcceptDocuments_ShouldPreserveAcceptanceDates_WhenDocumentsAreAlreadyAccepted()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager, termsAccepted:false,privacyPolicyAcknowledged:false);
        var tokenService = scope.ServiceProvider.GetRequiredService<IAccessTokenService>();
        var req = new AcceptDocumentsRequest(true,true,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
        AuthHelper.AuthorizeClient(_client,user,tokenService);
        var acceptedAt = DateTime.UtcNow.AddDays(-7);
        user.TermsAcceptedAt = acceptedAt;
        user.PrivacyPolicyAcknowledgedAt = acceptedAt;
        user.PrivacyPolicyVersion = LegalDocumentVersions.PrivacyPolicy;
        user.TermsVersion = LegalDocumentVersions.Terms;
        await db.SaveChangesAsync();
        var res = await _client.PostAsJsonAsync("/api/auth/accept-documents",req);
        Assert.Equal(HttpStatusCode.OK,res.StatusCode);
        db.ChangeTracker.Clear();
        var userEnd = await db.Users.FirstOrDefaultAsync(x=>x.Id==user.Id);
        Assert.NotNull(userEnd);
        Assert.Equal(acceptedAt,userEnd.TermsAcceptedAt);
        Assert.Equal(acceptedAt,userEnd.PrivacyPolicyAcknowledgedAt);
        Assert.Equal(LegalDocumentVersions.Terms,userEnd.TermsVersion);
        Assert.Equal(LegalDocumentVersions.PrivacyPolicy, userEnd.PrivacyPolicyVersion);
    }
    [Theory]
    [InlineData(true,false)]
    [InlineData(false,true)]
    [InlineData(true,true)]
    public async Task AcceptDocuments_ShouldUpdateOnlyOutdatedDocument(
        bool isTermsOutdated,
        bool isPolicyOutdated)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager, termsAccepted:false,privacyPolicyAcknowledged:false);
        var tokenService = scope.ServiceProvider.GetRequiredService<IAccessTokenService>();
        AuthHelper.AuthorizeClient(_client,user,tokenService);
        var acceptedAt = DateTime.UtcNow.AddDays(-7);
        user.TermsVersion = isTermsOutdated ? "outdated" : LegalDocumentVersions.Terms;
        user.TermsAcceptedAt = acceptedAt;
        user.PrivacyPolicyVersion = isPolicyOutdated ?  "outdated": LegalDocumentVersions.PrivacyPolicy;
        user.PrivacyPolicyAcknowledgedAt = acceptedAt;
        await db.SaveChangesAsync();
        var req = new AcceptDocumentsRequest(true,true,LegalDocumentVersions.Terms,LegalDocumentVersions.PrivacyPolicy);
        var res = await _client.PostAsJsonAsync("/api/auth/accept-documents",req);
        db.ChangeTracker.Clear();
        var userAfter = await db.Users.FirstOrDefaultAsync(x=>x.Id == user.Id);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.NotNull(userAfter);
        Assert.Equal(LegalDocumentVersions.Terms, userAfter.TermsVersion);
        Assert.Equal(LegalDocumentVersions.PrivacyPolicy, userAfter.PrivacyPolicyVersion);
        if (isTermsOutdated)
        {
            Assert.True(userAfter.TermsAcceptedAt > acceptedAt);
        }
        else
        {
            Assert.Equal(acceptedAt, userAfter.TermsAcceptedAt);
        }

        if (isPolicyOutdated)
        {
            Assert.True(userAfter.PrivacyPolicyAcknowledgedAt > acceptedAt);
        }
        else
        {
            Assert.Equal(acceptedAt, userAfter.PrivacyPolicyAcknowledgedAt);
        }
    }

    [Theory]
    [InlineData(DocumentAcceptanceState.AcceptedCurrentVersion, DocumentAcceptanceState.AcceptedCurrentVersion,true, true)]
    [InlineData(DocumentAcceptanceState.NotAccepted, DocumentAcceptanceState.NotAccepted,false, false)]
    [InlineData(DocumentAcceptanceState.AcceptedOutdatedVersion, DocumentAcceptanceState.AcceptedCurrentVersion,false, true)]
    [InlineData(DocumentAcceptanceState.AcceptedCurrentVersion, DocumentAcceptanceState.AcceptedOutdatedVersion,true, false)]
    [InlineData(DocumentAcceptanceState.MissingAcceptanceDate, DocumentAcceptanceState.AcceptedCurrentVersion,false, true)]
    [InlineData(DocumentAcceptanceState.AcceptedCurrentVersion, DocumentAcceptanceState.MissingAcceptanceDate,true, false)]
    public async Task Login_ShouldReturnCorrectLegalDocumentAcceptanceStatus(
        DocumentAcceptanceState termsState,
        DocumentAcceptanceState privacyPolicyState,
        bool expectedTermsAccepted,
        bool expectedPrivacyPolicyAcknowledged)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager, termsAccepted:false,privacyPolicyAcknowledged:false);
        SetLegalDocumentState(user,termsState,privacyPolicyState);
        await db.SaveChangesAsync();
        var req = new LoginRequest(user.Email,"Password123!");
        var res = await _client.PostAsJsonAsync("/api/auth/login",req);
        Assert.Equal(HttpStatusCode.OK,res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.Equal(expectedTermsAccepted,body.TermsAccepted);
        Assert.Equal(expectedPrivacyPolicyAcknowledged,body.PrivacyPolicyAcknowledged);
    }

    [Theory]
    [InlineData(DocumentAcceptanceState.AcceptedCurrentVersion, DocumentAcceptanceState.AcceptedCurrentVersion,true, true)]
    [InlineData(DocumentAcceptanceState.NotAccepted, DocumentAcceptanceState.NotAccepted,false, false)]
    [InlineData(DocumentAcceptanceState.AcceptedOutdatedVersion, DocumentAcceptanceState.AcceptedCurrentVersion,false, true)]
    [InlineData(DocumentAcceptanceState.AcceptedCurrentVersion, DocumentAcceptanceState.AcceptedOutdatedVersion,true, false)]
    [InlineData(DocumentAcceptanceState.MissingAcceptanceDate, DocumentAcceptanceState.AcceptedCurrentVersion,false, true)]
    [InlineData(DocumentAcceptanceState.AcceptedCurrentVersion, DocumentAcceptanceState.MissingAcceptanceDate,true, false)]
    public async Task Refresh_ShouldReturnCorrectLegalDocumentAcceptanceStatus(
    DocumentAcceptanceState termsState,
    DocumentAcceptanceState privacyPolicyState,
    bool expectedTermsAccepted,
    bool expectedPrivacyPolicyAcknowledged)
    {
        //Arrange
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager, termsAccepted:false,privacyPolicyAcknowledged:false);
        using var client = _factory.CreateTrustedClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false
            });
        var loginReq = new LoginRequest(user.Email!, "Password123!");
        var response = await client.PostAsJsonAsync("/api/auth/login", loginReq);
        Assert.True(response.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        SetLegalDocumentState(user,termsState,privacyPolicyState);
        await db.SaveChangesAsync();
        Assert.True(response.Headers.TryGetValues(
            "Set-Cookie", out var cookies));

        var cookie = Assert.Single(
            cookies, x => x.StartsWith("refreshToken="));
        //Act
        using var request = new HttpRequestMessage(
            HttpMethod.Post, "/api/auth/refresh");
        request.Headers.Add("Cookie", cookie.Split(';')[0]);
        var res = await client.SendAsync(request);
        //Assert
        Assert.Equal(HttpStatusCode.OK,res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.Equal(expectedTermsAccepted,body.TermsAccepted);
        Assert.Equal(expectedPrivacyPolicyAcknowledged,body.PrivacyPolicyAcknowledged);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("https://evil.example")]
    [InlineData("http://localhost:5173")]
    [InlineData("https://localhost:5174")]
    [InlineData("null")]
    public async Task Refresh_ShouldReturnForbidden_WhenOriginIsMissingOrUntrusted(
    string? origin)
    {
     //Arrange
     using var scope = _factory.Services.CreateScope();
     var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
     var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
     var user = await UserHelper.CreateUserAsync(userManager, termsAccepted:false,privacyPolicyAcknowledged:false);
     using var client = _factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            HandleCookies = false
        });
    var loginReq = new LoginRequest(user.Email!, "Password123!");
    var response = await client.PostAsJsonAsync("/api/auth/login", loginReq);
    Assert.True(response.Headers.Contains("Set-Cookie"));
    Assert.Equal(HttpStatusCode.OK,response.StatusCode);
    Assert.True(response.Headers.TryGetValues(
        "Set-Cookie", out var cookies));

    var cookie = Assert.Single(
        cookies, x => x.StartsWith("refreshToken="));
    var refreshToken = await db.RefreshTokens.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync();
    var token = Assert.Single(refreshToken);
    Assert.Null(token.RevokedAtUtc);
    //Act
    var request = new HttpRequestMessage(
        HttpMethod.Post, "/api/auth/refresh");
    if (origin is not null)
    {
        request.Headers.Add("Origin", origin);
    }
    request.Headers.Add("Cookie", cookie.Split(';')[0]);
    var res = await client.SendAsync(request);
    
    //Assert   
    Assert.Equal(HttpStatusCode.Forbidden,res.StatusCode);
    Assert.False(res.Headers.Contains("Set-Cookie"));
    var refreshTokenAfter = await db.RefreshTokens.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync();
    var tokenAfter = Assert.Single(refreshTokenAfter);
    Assert.Null(tokenAfter.RevokedAtUtc);
    }
    [Theory]
    [InlineData(null)]
    [InlineData("https://evil.example")]
    [InlineData("http://localhost:5173")]
    [InlineData("https://localhost:5174")]
    [InlineData("null")]
    public async Task Logout_ShouldReturnForbidden_WhenOriginIsMissingOrUntrusted(
    string? origin)
    {
        //Arrange
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await UserHelper.CreateUserAsync(userManager, termsAccepted:false,privacyPolicyAcknowledged:false);
        using var client = _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                HandleCookies = false
            });
        var loginReq = new LoginRequest(user.Email!, "Password123!");
        var response = await client.PostAsJsonAsync("/api/auth/login", loginReq);
        Assert.True(response.Headers.Contains("Set-Cookie"));
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        Assert.True(response.Headers.TryGetValues(
            "Set-Cookie", out var cookies));

        var cookie = Assert.Single(
            cookies, x => x.StartsWith("refreshToken="));
        var refreshToken = await db.RefreshTokens.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync();
        var token = Assert.Single(refreshToken);
        Assert.Null(token.RevokedAtUtc);
        //Act
        using var request = new HttpRequestMessage(
            HttpMethod.Post, "/api/auth/logout");
        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }
        request.Headers.Add("Cookie", cookie.Split(';')[0]);
        var res = await client.SendAsync(request);
        
        //Assert   
        Assert.Equal(HttpStatusCode.Forbidden,res.StatusCode);
        Assert.False(res.Headers.Contains("Set-Cookie"));
        var refreshTokenAfter = await db.RefreshTokens.AsNoTracking().Where(x => x.UserId == user.Id).ToListAsync();
        var tokenAfter = Assert.Single(refreshTokenAfter);
        Assert.Equal(token.Id, tokenAfter.Id);
        Assert.Null(tokenAfter.RevokedAtUtc);
    }

    private static void SetLegalDocumentState(
        ApplicationUser user,
        DocumentAcceptanceState termsState,
        DocumentAcceptanceState privacyPolicyState)
    {
        switch(termsState)
        {

        case DocumentAcceptanceState.AcceptedCurrentVersion:
            user.TermsVersion = LegalDocumentVersions.Terms;
            user.TermsAcceptedAt = DateTime.UtcNow;
            break;
        case DocumentAcceptanceState.AcceptedOutdatedVersion:
            user.TermsVersion = "outdated";
            user.TermsAcceptedAt = DateTime.UtcNow;
            break;
        case DocumentAcceptanceState.MissingAcceptanceDate:
            user.TermsVersion = LegalDocumentVersions.Terms;
            user.TermsAcceptedAt = null; //dopisuje zeby było to jawne
            break;
        case DocumentAcceptanceState.NotAccepted: //tez zeby bylo jawne
            user.TermsVersion = null;
            user.TermsAcceptedAt = null;
            break;
        default:
            throw new ArgumentOutOfRangeException(nameof(termsState));
        }


        switch(privacyPolicyState)
        {
        case DocumentAcceptanceState.AcceptedCurrentVersion:
            user.PrivacyPolicyVersion = LegalDocumentVersions.PrivacyPolicy;
            user.PrivacyPolicyAcknowledgedAt = DateTime.UtcNow;
            break;
        case DocumentAcceptanceState.AcceptedOutdatedVersion:
            user.PrivacyPolicyVersion = "outdated";
            user.PrivacyPolicyAcknowledgedAt = DateTime.UtcNow;
            break;
        case DocumentAcceptanceState.MissingAcceptanceDate:
            user.PrivacyPolicyVersion = LegalDocumentVersions.PrivacyPolicy;
            user.PrivacyPolicyAcknowledgedAt = null; //dopisuje zeby było to jawne
            break;
        case DocumentAcceptanceState.NotAccepted: //tez zeby bylo jawne
            user.PrivacyPolicyVersion = null;
            user.PrivacyPolicyAcknowledgedAt = null;
            break;
        default:
            throw new ArgumentOutOfRangeException(nameof(privacyPolicyState));
        }
    }


    public enum DocumentAcceptanceState
    {
        NotAccepted,
        AcceptedCurrentVersion,
        AcceptedOutdatedVersion,
        MissingAcceptanceDate
    }
}