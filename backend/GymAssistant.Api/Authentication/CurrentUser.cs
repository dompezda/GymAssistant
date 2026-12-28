using System.IdentityModel.Tokens.Jwt;

namespace GymAssistant.Api.Authentication;
public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid UserId
    {
        get
        {
            if (!TryGetUserId(out var userId))
            {
                throw new InvalidOperationException(
                    "The current user is not authenticated.");
            }

            return userId;
        }
    }

    public bool TryGetUserId(out Guid result)
    {
            var userIdClaim = _httpContextAccessor.HttpContext?.User
                .FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            return Guid.TryParse(userIdClaim,out result);
    }
}