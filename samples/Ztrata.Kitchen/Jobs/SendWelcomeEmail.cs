using Ztrata.Kitchen.Services;
using Ztrata.Queues;

namespace Ztrata.Kitchen.Jobs;

[Retry(3)]
public record SendWelcomeEmail(int UserId) : IShouldQueue
{
    public async Task HandleAsync(IUserRepository users, IMailer mailer, CancellationToken cancellationToken)
    {
        // The user may have been deleted since the job was dispatched.
        if (users.Find(UserId) is { } user)
        {
            await mailer.SendAsync(user.Name, $"Welcome, {user.Name}!", cancellationToken);
        }
    }
}
