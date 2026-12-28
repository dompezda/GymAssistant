using GymAssistant.Api.Models;
namespace GymAssistant.Api.LegalDocuments;


public interface ILegalDocumentService
{


    LegalDocumentStatus GetStatus(ApplicationUser user);

    Task<LegalDocumentStatus?> GetStatusAsync(Guid userId);
}