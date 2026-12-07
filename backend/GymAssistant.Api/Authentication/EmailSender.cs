using Microsoft.Extensions.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

public class EmailSender : IEmailSender
{
    private readonly SmtpOptions _options;
    public EmailSender(IOptions<SmtpOptions> options)
    {
        _options = options.Value;
    }


    public async Task SendPasswordResetEmailAsync(
        string email,
        string resetLink,
        CancellationToken cancellationToken = default)
    {
        var msg = new MimeMessage();

        msg.From.Add(new MailboxAddress(
            _options.FromName,
            _options.FromEmail));

        msg.To.Add(MailboxAddress.Parse(email));

        msg.Subject = "Resetowanie hasła - GymAssistant";

        msg.Body = new TextPart("plain")
        {
            Text = $"Aby zresetować hasło, otwórz link: {resetLink}"
        };
        await SendEmailAsync(msg, cancellationToken);
        
    }
    
    public async Task SendEmailConfirmationEmailAsync(
        string email,
        string confirmationLink,
        CancellationToken cancellationToken = default)
    {
        var msg = new MimeMessage();

        msg.From.Add(new MailboxAddress(
            _options.FromName,
            _options.FromEmail));

        msg.To.Add(MailboxAddress.Parse(email));

        msg.Subject = "Potwierdzenie adresu e-mail - GymAssistant";

        msg.Body = new TextPart("plain")
        {
            Text = $"Aby potwierdzić adres e-mail, otwórz link: {confirmationLink}"
        };
        await SendEmailAsync(msg, cancellationToken);
    }


    private async Task SendEmailAsync(MimeMessage msg, CancellationToken cancellationToken = default)
    {
        bool hasUsername = !string.IsNullOrWhiteSpace(_options.Username);
        bool hasPassword = !string.IsNullOrWhiteSpace(_options.Password);
        if (hasUsername != hasPassword)
        {
            throw new InvalidOperationException(
                "SMTP username and password must be configured together.");
        }


        if (hasUsername && !_options.UseSsl)
        {
            throw new InvalidOperationException(
                "SMTP authentication requires a secure connection.");
        }
        using var client = new SmtpClient();
        await client.ConnectAsync(
            _options.Host,
            _options.Port,
            _options.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.None,
            cancellationToken);

                
        if (hasUsername)
        {
            await client.AuthenticateAsync(
                _options.Username!,
                _options.Password!,
                cancellationToken);
        }

        await client.SendAsync(msg,cancellationToken);
        await client.DisconnectAsync(true,cancellationToken);
    }
}