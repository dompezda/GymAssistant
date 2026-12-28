using GymAssistant.Api.Configuration;
using GymAssistant.Api.Models;
using Microsoft.AspNetCore.Identity;

public static class UserHelper
{
    public static async Task<ApplicationUser> CreateUserAsync(
    UserManager<ApplicationUser> userManager,
    string password = "Password123!", bool confirmEmail = true,
    bool termsAccepted = true, bool privacyPolicyAcknowledged  = true)
    {
        var guid = Guid.NewGuid().ToString();

        var user = new ApplicationUser
        {
            UserName = guid,
            Email = $"{guid}@example.com",
            EmailConfirmed = confirmEmail
        };
        if(termsAccepted)
        {
            user.TermsAcceptedAt = DateTime.UtcNow;
            user.TermsVersion = LegalDocumentVersions.Terms;
        }
        if(privacyPolicyAcknowledged)
        {
            user.PrivacyPolicyAcknowledgedAt = DateTime.UtcNow;
            user.PrivacyPolicyVersion = LegalDocumentVersions.PrivacyPolicy;
        }

        var result = await userManager.CreateAsync(user, password);
        
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Nie udało się utworzyć użytkownika: " +
                string.Join(", ", result.Errors.Select(e => e.Description)));
        }
        return user;
    }
}