using Microsoft.AspNetCore.Authentication;

public class TrustedOriginFilter : IEndpointFilter
{
    private readonly string _frontendOrigin;
    public TrustedOriginFilter(IConfiguration configuration)
    {
        var origin = configuration["Frontend:Origin"];
        if (string.IsNullOrWhiteSpace(origin))
            throw new InvalidOperationException("Frontend:Origin is not configured.");

        _frontendOrigin = origin;
    }
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var origin = context.HttpContext.Request.Headers["Origin"].ToString();
        if(string.IsNullOrWhiteSpace(origin) || origin != _frontendOrigin)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }
        return await next(context);
        
    }
}