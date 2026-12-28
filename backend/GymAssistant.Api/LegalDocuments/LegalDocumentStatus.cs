namespace GymAssistant.Api.LegalDocuments;

public record LegalDocumentStatus(
    bool TermsAccepted,
    bool PrivacyPolicyAcknowledged);