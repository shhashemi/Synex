using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Synex.Server.Email;

public interface IEmailSender
{
    /// <summary>Sends a plain-text message; throws if it cannot be handed over.</summary>
    Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken = default);
}

/// <summary>The <c>Smtp</c> configuration section. Keep the password in user-secrets or the environment.</summary>
public sealed class SmtpOptions
{
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public string? User { get; set; }

    public string? Password { get; set; }

    public string? From { get; set; }
}

/// <summary>SMTP delivery, always encrypted: implicit TLS on port 465, otherwise STARTTLS is required.</summary>
public sealed class SmtpEmailSender(SmtpOptions options) : IEmailSender
{
    public async Task SendAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(options.Host) || string.IsNullOrWhiteSpace(options.From))
        {
            throw new InvalidOperationException("Smtp:Host and Smtp:From are not configured.");
        }

        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Synex", options.From));
        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient { Timeout = 15_000 };
        var security = options.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        await client.ConnectAsync(options.Host, options.Port, security, cancellationToken);

        if (!string.IsNullOrEmpty(options.User))
        {
            await client.AuthenticateAsync(options.User, options.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}

/// <summary>Development only, when no SMTP host is set: writes the message to the console log.</summary>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        logger.LogWarning("Email not sent (no SMTP host). To {Recipient}: {Body}", recipient, body);
        return Task.CompletedTask;
    }
}
