using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ztrata.Mail;
using Ztrata.Queues;

namespace Ztrata.Authentication;

/// <summary>
/// Emails a link to reset a password, if there is such a user. Looking that up here, and not in the request, keeps the time that the
/// request takes from telling.
/// </summary>
/// <remarks>Queues can store jobs, so they never hold a link. Those that are already queued must stay readable if this changes.</remarks>
[JobName("ztrata.authentication.send-password-reset")]
internal sealed record SendPasswordReset(string Email) : IShouldQueue;

/// <summary>Emails a link to confirm an email.</summary>
/// <param name="Stamp">
/// Only set if the email is a new one. The user's security stamp from when they asked, so that a password that is changed before the
/// job runs cancels it too. It is of no use to anyone without the app's data protection keys.
/// </param>
/// <remarks><inheritdoc cref="SendPasswordReset"/></remarks>
[JobName("ztrata.authentication.send-email-confirmation")]
internal sealed record SendEmailConfirmation(string UserId, string Email, string? Stamp) : IShouldQueue;

internal static class LinkJobs
{
    /// <summary>How many seconds to wait before the first retry. The wait doubles each time, as for any queued email.</summary>
    private const int RetryDelay = 30;

    public static void Register<TUser>(IServiceCollection services)
        where TUser : class
    {
        Add<SendPasswordReset>(static (job, sender, token) => sender.SendAsync(job, token));
        Add<SendEmailConfirmation>(static (job, sender, token) => sender.SendAsync(job, token));

        void Add<TJob>(Func<TJob, LinkSender<TUser>, CancellationToken, Task> send)
            where TJob : IShouldQueue =>
            JobRegistration.AddJob<TJob>(
                services,
                (job, provider, token) => send(job, provider.GetRequiredService<LinkSender<TUser>>(), token),
                static provider => provider.GetRequiredService<IOptions<MailOptions>>().Value.Retries,
                RetryDelay,
                static exception => exception is not MailRefusedException { IsPermanent: true });
    }
}
