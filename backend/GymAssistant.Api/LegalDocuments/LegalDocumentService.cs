
using GymAssistant.Api.Configuration;
using GymAssistant.Api.Data;
using GymAssistant.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GymAssistant.Api.LegalDocuments;

public class LegalDocumentService : ILegalDocumentService
{
    private readonly AppDbContext _dbContext;
    public LegalDocumentService(AppDbContext appDbContext)
    {
        _dbContext = appDbContext;
    }
    public LegalDocumentStatus GetStatus(ApplicationUser user)
    {    
        return new LegalDocumentStatus(
            TermsAccepted: user.TermsVersion == LegalDocumentVersions.Terms && user.TermsAcceptedAt!=null,
            PrivacyPolicyAcknowledged:user.PrivacyPolicyVersion == LegalDocumentVersions.PrivacyPolicy && user.PrivacyPolicyAcknowledgedAt!=null
        );
    }

    public async Task<LegalDocumentStatus?> GetStatusAsync(Guid userId)
    {
        var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(x=>x.Id == userId);
        if(user ==null)
            return null;
        return GetStatus(user);        
    }
}