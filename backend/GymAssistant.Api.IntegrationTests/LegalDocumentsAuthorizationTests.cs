using System.Net;
using GymAssistant.Api.Authentication;
using GymAssistant.Api.Data;
using GymAssistant.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
[Collection("DbCollection")]
public class LegalDocumentsAuthorizationTests : IClassFixture<GymAssistantWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly GymAssistantWebApplicationFactory _factory;
    public LegalDocumentsAuthorizationTests(GymAssistantWebApplicationFactory factory)
    {
        _factory = factory;    
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ProtectedEndpoint_ShouldReturnUnauthorized_WhenAccessTokenIsMissing()
    {
        //Act
        var res = await _client.GetAsync("/api/exercises");

        //Assert
        Assert.Equal(HttpStatusCode.Unauthorized,res.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_ShouldReturnOk_WhenLegalDocumentsAreCurrent()
    {
        //Arrange
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var tokenService = scope.ServiceProvider.GetRequiredService<IAccessTokenService>();
        var user = await UserHelper.CreateUserAsync(userManager);
        AuthHelper.AuthorizeClient(_client,user,tokenService);

        //Act
        var res = await _client.GetAsync("/api/exercises");

        //Assert
        Assert.Equal(HttpStatusCode.OK,res.StatusCode);
    }

    [Theory]
    [InlineData(true,false)]
    [InlineData(false,false)]
    [InlineData(false,true)]
    public async Task ProtectedEndpoint_ShouldReturnForbidden_WhenLegalDocumentsAreNotAccepted(bool termsAccepted,bool privacyAcknowledge)
    {
        //Arrange
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var tokenService = scope.ServiceProvider.GetRequiredService<IAccessTokenService>();
        var user = await UserHelper.CreateUserAsync(userManager,termsAccepted:termsAccepted,privacyPolicyAcknowledged:privacyAcknowledge);
        AuthHelper.AuthorizeClient(_client,user,tokenService);
        
        //Act
        var res = await _client.GetAsync("/api/exercises");

        //Assert
        Assert.Equal(HttpStatusCode.Forbidden,res.StatusCode);
    }

    [Theory]
    [InlineData(true,true)]
    [InlineData(false,true)]
    [InlineData(true,false)]
    public async Task ProtectedEndpoint_ShouldReturnForbidden_WhenLegalDocumentVersionsAreOutdated(bool termsOutdated, bool privacyOutdated)
    {
        //Arrange
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var tokenService = scope.ServiceProvider.GetRequiredService<IAccessTokenService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await UserHelper.CreateUserAsync(userManager);
        if(termsOutdated)
            user.TermsVersion = "outdated";
        if(privacyOutdated)
            user.PrivacyPolicyVersion = "outdated";
        await db.SaveChangesAsync();
        AuthHelper.AuthorizeClient(_client,user,tokenService);

        //Act
        var res = await _client.GetAsync("/api/exercises");

        //Assert
        Assert.Equal(HttpStatusCode.Forbidden,res.StatusCode);
    }

    [Theory]
    [InlineData(true,false)]
    [InlineData(true,true)]
    [InlineData(false,true)]
    public async Task ProtectedEndpoint_ShouldReturnForbidden_WhenLegalDocumentAcceptanceDatesAreMissing(bool termsDateMissing, bool privacyDateMissing)
    {
        //Arrange
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var tokenService = scope.ServiceProvider.GetRequiredService<IAccessTokenService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await UserHelper.CreateUserAsync(userManager);
        if(termsDateMissing)
            user.TermsAcceptedAt = null;
        if(privacyDateMissing)
            user.PrivacyPolicyAcknowledgedAt = null;
        await db.SaveChangesAsync();
        AuthHelper.AuthorizeClient(_client,user,tokenService);

        //Act
        var res = await _client.GetAsync("/api/exercises");

        //Assert
        Assert.Equal(HttpStatusCode.Forbidden,res.StatusCode);
    }
}