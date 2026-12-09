using Microsoft.AspNetCore.Identity;

public class EmailConfirmationTokenProviderOptions : DataProtectionTokenProviderOptions
{
    public EmailConfirmationTokenProviderOptions()
    {
        TokenLifespan = TimeSpan.FromHours(24);
        Name = "EmailConfirmationTokenProviderGA";
    }
}