using System.Globalization;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Ztrata.Mail;

/// <summary>Sends each email over a connection of its own.</summary>
internal sealed class SmtpTransport(IOptions<MailOptions> options) : IMailTransport
{
    public async Task SendAsync(MailMessage message, CancellationToken cancellationToken)
    {
        var smtp = options.Value.Smtp;
        using var mime = ToMime(message);
        using var client = new SmtpClient { Timeout = int.MaxValue };

        // Used instead of the client's own timeout. That one is for each step, so a slow server could take many times as long.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(smtp.Timeout);
        try
        {
            await client.ConnectAsync(smtp.Host!, smtp.Port, ToSocketOptions(smtp), timeout.Token);
            if (!string.IsNullOrEmpty(smtp.Username))
            {
                await client.AuthenticateAsync(smtp.Username, smtp.Password!, timeout.Token);
            }

            await client.SendAsync(new SmtpSendRequest(mime), timeout.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                string.Create(CultureInfo.InvariantCulture, $"The mail server didn't accept the email within {smtp.Timeout.TotalSeconds:0.###} seconds."),
                exception);
        }
        catch (SmtpCommandException exception)
        {
            // Not kept as the inner exception, as that would be logged with the addresses in it.
            throw new MailRefusedException((int)exception.StatusCode, exception.ResponseText ?? "");
        }
        catch (AuthenticationException exception)
        {
            // Not kept as the inner exception either, as what the server said can include the account's address.
            // Not a MailRefusedException, as the email itself is fine and can be sent once the settings are right.
            var status = exception.InnerException is SmtpCommandException refusal
                ? string.Create(CultureInfo.InvariantCulture, $" with status {(int)refusal.StatusCode}")
                : "";
            throw new System.Security.Authentication.AuthenticationException($"The mail server refused the username and password{status}.");
        }

        try
        {
            await client.DisconnectAsync(quit: true, timeout.Token);
        }
        catch (Exception)
        {
            // The server has already accepted the email. Failing now could make the app send it again.
        }
    }

    private static SecureSocketOptions ToSocketOptions(SmtpOptions smtp) => smtp.Security switch
    {
        SmtpSecurity.Tls => SecureSocketOptions.SslOnConnect,
        SmtpSecurity.StartTls => SecureSocketOptions.StartTls,
        SmtpSecurity.None => SecureSocketOptions.None,

        // MailKit's own Auto goes on without encryption if the server doesn't offer it.
        _ => smtp.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls,
    };

    private static MimeMessage ToMime(MailMessage message)
    {
        var body = new BodyBuilder { TextBody = message.Text, HtmlBody = message.Html };
        foreach (var attachment in message.Attachments)
        {
            body.Attachments.Add(attachment.Name, attachment.Content, ContentType.Parse(attachment.ContentType));
        }

        var mime = new MimeMessage
        {
            MessageId = message.Id,
            Date = message.Date,
            Subject = message.Subject,
            Body = body.ToMessageBody(),
        };
        mime.From.Add(ToMailbox(message.From));
        mime.To.AddRange(message.To.Select(ToMailbox));
        mime.Cc.AddRange(message.Cc.Select(ToMailbox));
        mime.Bcc.AddRange(message.Bcc.Select(ToMailbox)); // MailKit leaves these out of the headers it sends.
        mime.ReplyTo.AddRange(message.ReplyTo.Select(ToMailbox));
        return mime;
    }

    private static MailboxAddress ToMailbox(MailAddress address) => new(address.Name, address.Email);
}
