using System.Collections.Concurrent;

public class FakeEmailSender : IEmailSender
{
    public ConcurrentQueue<(string Email, string Link)> SentEmails { get; } = new();

    public Task SendEmailConfirmationEmailAsync(string email, string confirmationLink, CancellationToken cancellationToken = default)
    {
        SentEmails.Enqueue((email, confirmationLink));
        return Task.CompletedTask;
    }

    public Task SendPasswordResetEmailAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken = default)
    {
        SentEmails.Enqueue((email, resetLink));
        return Task.CompletedTask;
    }
}