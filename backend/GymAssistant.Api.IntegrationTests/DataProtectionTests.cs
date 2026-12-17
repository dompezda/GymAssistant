using GymAssistant.Api.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
[Collection("DbCollection")]
public class DataProtectionTests : IClassFixture<GymAssistantWebApplicationFactory>
{
    
    private readonly GymAssistantWebApplicationFactory _factory;
    public DataProtectionTests(GymAssistantWebApplicationFactory factory)
    {
        _factory = factory;    
    }
        
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EmailConfirmationToken_Validity_DependsOnKeyPersistence(bool preserveKeys)
    {
        var keysDirectory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
        try
        {
            Guid userId;
            string token;
            using(var firstFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddDataProtection()
                        .SetApplicationName("GymAssistant.Tests")
                        .PersistKeysToFileSystem(keysDirectory);
                });
            }))
            {
                using var scope = firstFactory.Services.CreateScope();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var user = await UserHelper.CreateUserAsync(userManager, confirmEmail: false);
                var activationToken = await userManager.GenerateEmailConfirmationTokenAsync(user);
                userId = user.Id;
                token = activationToken;
            }

            if(!preserveKeys)
            {
                keysDirectory.Delete(recursive: true);
                keysDirectory.Create();
            }

            using(var secondFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddDataProtection()
                        .SetApplicationName("GymAssistant.Tests")
                        .PersistKeysToFileSystem(keysDirectory);
                });
            }))
            {
                using var scope = secondFactory.Services.CreateScope();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var user = await userManager.FindByIdAsync(userId.ToString());
                Assert.NotNull(user);
                Assert.False(user.EmailConfirmed);
                var result = await userManager.ConfirmEmailAsync(user, token);
                Assert.Equal(preserveKeys, result.Succeeded);
                Assert.Equal(preserveKeys, user.EmailConfirmed);
            }
        }
        finally
        {
            if (Directory.Exists(keysDirectory.FullName))
            {
                keysDirectory.Delete(recursive: true);
            }
        }
    }


    
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PasswordResetToken_Validity_DependsOnKeyPersistence(bool preserveKeys)
    {
        const string oldPassword = "Password123!";
        const string newPassword = "NewPassword123!";
        var keysDirectory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
        try
        {
            Guid userId;
            string token;
            using(var firstFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddDataProtection()
                        .SetApplicationName("GymAssistant.Tests")
                        .PersistKeysToFileSystem(keysDirectory);
                });
            }))
            {
                using var scope = firstFactory.Services.CreateScope();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var user = await UserHelper.CreateUserAsync(userManager,oldPassword, confirmEmail: false);
                var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
                userId = user.Id;
                token = resetToken;
            }

            if(!preserveKeys)
            {
                keysDirectory.Delete(recursive: true);
                keysDirectory.Create();
            }

            using(var secondFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.AddDataProtection()
                        .SetApplicationName("GymAssistant.Tests")
                        .PersistKeysToFileSystem(keysDirectory);
                });
            }))
            {
                using var scope = secondFactory.Services.CreateScope();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var user = await userManager.FindByIdAsync(userId.ToString());
                Assert.NotNull(user);
                Assert.False(user.EmailConfirmed);
                var result = await userManager.ResetPasswordAsync(user, token, newPassword);
                Assert.Equal(preserveKeys, result.Succeeded);
                Assert.Equal(preserveKeys,await userManager.CheckPasswordAsync(user, newPassword));
                Assert.Equal(!preserveKeys,await userManager.CheckPasswordAsync(user, oldPassword));
            }
        }
        finally
        {
            if (Directory.Exists(keysDirectory.FullName))
            {
                keysDirectory.Delete(recursive: true);
            }
        }
    }
    
}