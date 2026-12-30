using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Ztrata.Mail;

internal sealed class MailRenderer(IServiceProvider services, IOptions<MailOptions> options)
{
    public async Task<MailMessage> RenderAsync(Mailable mail, MailAddress? fallbackFrom = null, Uri? fallbackBaseUrl = null)
    {
        ArgumentNullException.ThrowIfNull(mail);
        var builder = mail.Write();
        var from = options.Value.From ?? fallbackFrom;
        if (builder.Component is { } component)
        {
            builder.ThrowIfIncomplete(from);

            // As in a job, the component gets services of its own. There may not be a request to take them from.
            await using var scope = services.CreateAsyncScope();
            var html = await MailView.RenderAsync(component, mail, scope.ServiceProvider);
            builder.SetRendered(MailHtml.Finish(html, mail.GetType().Name, options.Value.BaseUrl ?? fallbackBaseUrl));
        }

        return builder.ToMessage(from);
    }
}
