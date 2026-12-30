namespace Ztrata.Mail;

/// <summary>Sends emails. Inject it anywhere, including in jobs.</summary>
public interface IMailer
{
    /// <summary>Sends an email, and waits until the mail server has accepted it. In development, it is saved as a file instead.</summary>
    /// <exception cref="InvalidOperationException">The email has no sender, recipient or content.</exception>
    /// <exception cref="MailRefusedException">The mail server refused the email.</exception>
    /// <exception cref="System.Security.Authentication.AuthenticationException">The mail server refused the username and password.</exception>
    Task SendAsync(Mailable mail, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends an email in the background. It is rendered now, and this completes once it is in the queue.
    /// If sending fails, it is tried again as often as <see cref="MailOptions.Retries"/> says.
    /// </summary>
    /// <remarks>
    /// Every server that shares the queue must have a version of this package with this method, and call <c>UseMail()</c>.
    /// Others mark the email as failed, and it isn't sent.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The email has no sender, recipient or content, or can't be stored in the queue.</exception>
    Task QueueAsync(Mailable mail, CancellationToken cancellationToken = default);
}
