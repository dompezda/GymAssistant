public interface IEmailSender
{
    Task SendPasswordResetEmailAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken = default);

    Task SendEmailConfirmationEmailAsync(
        string email,
        string confirmationLink,
        CancellationToken cancellationToken = default);
}