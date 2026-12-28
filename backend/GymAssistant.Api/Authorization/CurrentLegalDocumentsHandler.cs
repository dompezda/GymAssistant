using GymAssistant.Api.Authentication;
using GymAssistant.Api.LegalDocuments;
using Microsoft.AspNetCore.Authorization;

public class CurrentLegalDocumentsHandler : AuthorizationHandler<CurrentLegalDocumentsRequirement>
{
    private readonly ICurrentUser _currentUser;
    private readonly ILegalDocumentService _legalDocumentService;
    public CurrentLegalDocumentsHandler(ICurrentUser current, ILegalDocumentService documentService)
    {
        _currentUser = current;
        _legalDocumentService = documentService;
    }
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, CurrentLegalDocumentsRequirement requirement)
    {
        if(context.User.Identity?.IsAuthenticated!=true)
            return;
        if(!_currentUser.TryGetUserId(out var userId))
            return;
        if(userId == Guid.Empty)
            return;
        var status = await _legalDocumentService.GetStatusAsync(userId);
        if(status==null)
            return;
        
        if(!status.PrivacyPolicyAcknowledged || !status.TermsAccepted)
            return;

        context.Succeed(requirement);
    }
}