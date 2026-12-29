using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

public class CustomAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();
    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        //CurrentLegalDocumentsRequirement
        if(authorizeResult.Forbidden && 
        authorizeResult.AuthorizationFailure?
            .FailedRequirements
            .OfType<CurrentLegalDocumentsRequirement>()
            .Any() == true)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "LEGAL_DOCUMENTS_ACCEPTANCE_REQUIRED"
            });
            return;
        }
        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}