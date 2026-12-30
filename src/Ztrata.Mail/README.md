# Ztrata.Mail

Send emails from [Ztrata](https://www.nuget.org/packages/Ztrata) apps. Each email is a class, and in development they are saved as files that you can open in a browser.

```sh
dotnet add package Ztrata.Mail --prerelease
```

Turn it on in `Program.cs`:

```csharp
builder.AddZtrata(options => options.UseMail());
```

Write an email, and send it with `IMailer`:

```csharp
using Ztrata.Mail;

public class WelcomeMail(User user) : Mailable
{
    protected override void Build(MailBuilder mail) => mail
        .To(user.Email, user.Name)
        .Subject($"Welcome, {user.Name}")
        .Text($"Hello {user.Name}!");
}
```

```csharp
await mailer.SendAsync(new WelcomeMail(user));
```

This waits for the mail server. To send it in the background, with retries if that fails, use the queue:

```csharp
await mailer.QueueAsync(new WelcomeMail(user));
```

A retry can send an email twice, and the queue holds the whole email, including private links. If servers share a queue, update all of them before you use `QueueAsync`, as older ones mark the email as failed. See [Queued Emails](https://github.com/ztrata/dotnet#queued-emails).

For HTML, write a Razor component with a parameter of the email's type, and use `.View<WelcomeEmail>()` instead of `Text`. Its CSS is moved inline, and a plain-text version is made from it:

```razor
@* WelcomeEmail.razor *@
@using Ztrata.Mail
@layout MailLayout

<h1>Welcome, @Mail.User.Name!</h1>
<p><a href="/projects">Create a project</a></p>

@code {
    [Parameter, EditorRequired]
    public required WelcomeMail Mail { get; set; }
}
```

This needs a public `User` property in `WelcomeMail`, and the app's address in `Mail:BaseUrl` for the link.

Set the sender and the mail server in the app's configuration, such as `appsettings.json`:

```json
{
  "Mail": {
    "From": { "Email": "hello@example.com", "Name": "My App" },
    "Smtp": { "Host": "smtp.example.com", "Username": "my-app" }
  }
}
```

Keep the password out of it, such as in the `Mail__Smtp__Password` environment variable.

See the [full documentation](https://github.com/ztrata/dotnet#mail).
