public class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }

    public string FromEmail {get;set;} = string.Empty;
    public string FromName {get;set;} = string.Empty;
    public bool UseSsl {get;set;} = false;

    public string? Username { get; set; }
    public string? Password { get; set; }
}