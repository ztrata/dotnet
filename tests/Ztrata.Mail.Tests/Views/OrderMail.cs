using Microsoft.AspNetCore.Components;

namespace Ztrata.Mail.Tests.Views;

public sealed class OrderMail(string name, int orderId) : Mailable
{
    public string Name => name;

    public int OrderId => orderId;

    protected override void Build(MailBuilder mail) => mail.To("ada@example.com").Subject("Shipped").View<OrderEmail>();
}

public sealed class ViewMail<TComponent>(string? text = null) : Mailable
    where TComponent : IComponent
{
    protected override void Build(MailBuilder mail)
    {
        mail.To("ada@example.com").View<TComponent>();
        if (text is not null)
        {
            mail.Text(text);
        }
    }
}

public interface IGreeter
{
    string Greet(string name);
}

public sealed class Greeter : IGreeter
{
    public string Greet(string name) => $"Hi {name}!";
}

/// <summary>Sends an order's email from a job, where there is no request.</summary>
public record SendOrderMail(string Name) : Queues.IShouldQueue
{
    public Task HandleAsync(IMailer mailer, CancellationToken cancellationToken) => mailer.SendAsync(new OrderMail(Name, 7), cancellationToken);
}
