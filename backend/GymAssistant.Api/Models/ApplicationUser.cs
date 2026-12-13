using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace GymAssistant.Api.Models;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public List<RefreshToken> RefreshTokens { get; set; } = new();

    public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? TermsAcceptedAt { get; set; }
    [MaxLength(32)]
    public string? TermsVersion { get; set; }

    public DateTime? PrivacyPolicyAcknowledgedAt { get; set; }
    [MaxLength(32)]
    public string? PrivacyPolicyVersion { get; set; }

}