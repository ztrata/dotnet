using Microsoft.Extensions.Hosting;

namespace Ztrata.Mail;

/// <summary>Settings for sending emails. They are read from <c>Mail</c> in the app's configuration, and can be changed in code.</summary>
public sealed class MailOptions
{
    /// <summary>Who emails are from, unless an email says otherwise.</summary>
    public MailAddress? From { get; set; }

    /// <summary>
    /// The app's address, such as <c>https://example.com</c>. It goes before the paths of links in emails that are components.
    /// </summary>
    public Uri? BaseUrl { get; set; }

    /// <summary>
    /// Really sends emails in development, instead of saving them as files.
    /// Turn it on to try out a mail server, and be careful not to email real people.
    /// </summary>
    public bool SendInDevelopment { get; set; }

    /// <summary>
    /// How many times to try again if an email from <see cref="IMailer.QueueAsync"/> can't be sent.
    /// The first wait is 30 seconds, and it doubles each time, up to one day.
    /// </summary>
    public int Retries { get; set; } = 5;

    /// <summary>The mail server that sends the emails.</summary>
    public SmtpOptions Smtp { get; } = new();

    internal bool SavesFiles(IHostEnvironment environment) => environment.IsDevelopment() && !SendInDevelopment;
}
