using Microsoft.Extensions.Hosting;

namespace Ztrata.Mail;

/// <summary>Settings for sending emails. They are read from <c>Mail</c> in the app's configuration, and can be changed in code.</summary>
public sealed class MailOptions
{
    /// <summary>Who emails are from, unless an email says otherwise.</summary>
    public MailAddress? From { get; set; }

    /// <summary>
    /// Really sends emails in development, instead of saving them as files.
    /// Turn it on to try out a mail server, and be careful not to email real people.
    /// </summary>
    public bool SendInDevelopment { get; set; }

    /// <summary>The mail server that sends the emails.</summary>
    public SmtpOptions Smtp { get; } = new();

    internal bool SavesFiles(IHostEnvironment environment) => environment.IsDevelopment() && !SendInDevelopment;
}
